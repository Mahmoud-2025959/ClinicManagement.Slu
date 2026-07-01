using ClinicManagement.Application.Contracts;
using ClinicManagement.Application.DTOs;
using ClinicManagement.Domain.Constants;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;

namespace ClinicManagement.Web.Controllers
{
    [Authorize]
    public class AppointmentController : Controller
    {
        private readonly IAppointmentService _appointmentService;
        private readonly IDoctorService _doctorService;
        private readonly IPatientService _patientService;
        private readonly ILogger<AppointmentController> _logger;

        public AppointmentController(
            IAppointmentService appointmentService,
            IDoctorService doctorService,
            IPatientService patientService,
            ILogger<AppointmentController> logger)
        {
            _appointmentService = appointmentService;
            _doctorService = doctorService;
            _patientService = patientService;
            _logger = logger;
        }

        // GET: /Appointment/MyAppointments
        [HttpGet]
        [Authorize(Roles = Roles.AdminSecretaryDoctorPatient)]
        public async Task<IActionResult> MyAppointments()
        {
            try
            {
                _logger.LogInformation("Loading current user appointments");
                var appointments = await _appointmentService.GetCurrentUserAppointmentsAsync(User);
                return View(appointments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading user appointments");
                TempData[TempDataKeys.Error] = "An error occurred while loading your appointments.";
                return View(new List<AppointmentDto>());
            }
        }

        // GET: /Appointment/Book
        [HttpGet]
        [Authorize(Roles = Roles.AdminSecretaryPatient)]
        public async Task<IActionResult> Book(Guid? doctorId, Guid? patientId)
        {
            try
            {
                var viewModel = new BookAppointmentViewModel
                {
                    AppointmentDate = DateTime.Today.AddDays(1),
                    StartTime = new TimeSpan(9, 0, 0),
                    EndTime = new TimeSpan(9, 30, 0),
                    AppointmentType = AppointmentType.GeneralCheckup
                };

                // For Patients: auto-fill their PatientId
                if (User.IsInRole(Roles.Patient))
                {
                    var patientDto = await _patientService.GetCurrentPatientAsync(User);
                    if (patientDto == null)
                    {
                        TempData[TempDataKeys.Warning] = AppointmentMessages.PatientProfileRequired;
                        return RedirectToAction("Create", "Patient");
                    }
                    viewModel.PatientId = patientDto.Id;
                    viewModel.CurrentPatientId = patientDto.Id;
                    viewModel.CurrentPatientName = $"{patientDto.FirstName} {patientDto.LastName}";
                    ViewBag.CurrentPatientId = patientDto.Id;
                }

                // For Admin/Secretary: pre-select PatientId from query-string
                if (patientId.HasValue && (User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Secretary)))
                {
                    viewModel.PatientId = patientId.Value;
                }

                // Pre-select doctor from query-string
                if (doctorId.HasValue)
                {
                    var doctor = await _doctorService.GetDoctorByIdAsync(doctorId.Value, User);
                    if (doctor != null)
                    {
                        viewModel.DoctorId = doctor.Id;
                        ViewBag.DoctorName = $"Dr. {doctor.FirstName} {doctor.LastName}";
                    }
                }

                await LoadBookingFormDataAsync();
                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading booking form");
                TempData[TempDataKeys.Error] = "An error occurred while loading booking form.";
                return RedirectToAction("List", "Doctor");
            }
        }

        // POST: /Appointment/Book
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roles.AdminSecretaryPatient)]
        public async Task<IActionResult> Book(BookAppointmentViewModel createAppointmentDto)
        {
            try
            {
                // Validate model
                if (!ModelState.IsValid)
                {
                    await LoadBookingFormDataAsync();
                    return View(createAppointmentDto);
                }

                // Auto-fill PatientId for Patients
                if (User.IsInRole(Roles.Patient) && createAppointmentDto.PatientId == Guid.Empty)
                {
                    var currentPatient = await _patientService.GetCurrentPatientAsync(User);
                    if (currentPatient != null)
                    {
                        createAppointmentDto.PatientId = currentPatient.Id;
                    }
                    else
                    {
                        TempData[TempDataKeys.Error] = PatientMessages.ProfileRequired;
                        return RedirectToAction("Create", "Patient");
                    }
                }

                // Validate required fields
                if (createAppointmentDto.PatientId == Guid.Empty)
                {
                    ModelState.AddModelError("PatientId", AppointmentMessages.SelectPatient);
                    await LoadBookingFormDataAsync();
                    return View(createAppointmentDto);
                }

                if (createAppointmentDto.DoctorId == Guid.Empty)
                {
                    ModelState.AddModelError("DoctorId", AppointmentMessages.SelectDoctor);
                    await LoadBookingFormDataAsync();
                    return View(createAppointmentDto);
                }

                // Validate date and time
                if (createAppointmentDto.AppointmentDate < DateTime.Today)
                {
                    ModelState.AddModelError("AppointmentDate", AppointmentMessages.DateNotInPast);
                    await LoadBookingFormDataAsync();
                    return View(createAppointmentDto);
                }

                if (createAppointmentDto.EndTime <= createAppointmentDto.StartTime)
                {
                    ModelState.AddModelError("EndTime", "End time must be after start time.");
                    await LoadBookingFormDataAsync();
                    return View(createAppointmentDto);
                }

                // Check availability
                var isAvailable = await _appointmentService.CheckAvailabilityAsync(
                    createAppointmentDto.DoctorId,
                    createAppointmentDto.AppointmentDate,
                    createAppointmentDto.StartTime,
                    createAppointmentDto.EndTime);

                if (!isAvailable)
                {
                    ModelState.AddModelError(string.Empty, AppointmentMessages.SlotNotAvailable);
                    await LoadBookingFormDataAsync();
                    return View(createAppointmentDto);
                }

                // Create appointment
                var appointmentCreateDto = new CreateAppointmentDto
                {
                    PatientId = createAppointmentDto.PatientId,
                    DoctorId = createAppointmentDto.DoctorId,
                    AppointmentDate = createAppointmentDto.AppointmentDate,
                    StartTime = createAppointmentDto.StartTime,
                    EndTime = createAppointmentDto.EndTime,
                    AppointmentType = createAppointmentDto.AppointmentType,
                    Description = createAppointmentDto.Description,
                    Reason = createAppointmentDto.Reason,
                    Notes = createAppointmentDto.Notes
                };
                var appointmentDto = await _appointmentService.CreateAppointmentAsync(appointmentCreateDto, User);

                // Get patient and doctor info for success message
                var patient = await _patientService.GetPatientByIdAsync(createAppointmentDto.PatientId, User);
                var doctor = await _doctorService.GetDoctorByIdAsync(createAppointmentDto.DoctorId, User);

                TempData[TempDataKeys.Success] = $"Appointment booked successfully! " +
                    $"Appointment #: {appointmentDto.AppointmentNumber}, " +
                    $"Date: {appointmentDto.AppointmentDate:dd/MM/yyyy}, " +
                    $"Time: {appointmentDto.StartTime:hh\\:mm} - {appointmentDto.EndTime:hh\\:mm}";

                return RedirectToAppropriatePage();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error booking appointment");

                // User-friendly error messages
                var errorMessage = ex.Message.Contains("conflict", StringComparison.OrdinalIgnoreCase)
                    ? AppointmentMessages.ConflictSlot
                    : $"An error occurred while booking appointment: {ex.Message}";

                TempData[TempDataKeys.Error] = errorMessage;
                await LoadBookingFormDataAsync();
                return View(createAppointmentDto);
            }
        }

        private async Task LoadBookingFormDataAsync()
        {
            try
            {
                var doctors = await _doctorService.GetAllDoctorsAsync(User);
                ViewBag.Doctors = doctors.Select(d => new SelectListItem
                {
                    Value = d.Id.ToString(),
                    Text = $"Dr. {d.FirstName} {d.LastName} - {d.SpecializationName}"
                }).ToList();

                if (User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Secretary))
                {
                    var patients = await _patientService.GetAllPatientsAsync(User);
                    ViewBag.Patients = patients.Select(p => new SelectListItem
                    {
                        Value = p.Id.ToString(),
                        Text = $"{p.FirstName} {p.LastName} - {p.Email}"
                    }).ToList();
                }
                else if (User.IsInRole(Roles.Patient))
                {
                    var currentPatient = await _patientService.GetCurrentPatientAsync(User);
                    if (currentPatient != null)
                    {
                        ViewBag.CurrentPatient = currentPatient;

                        ViewBag.Patients = new List<SelectListItem>
                    {
                        new SelectListItem
                        {
                            Value = currentPatient.Id.ToString(),
                            Text = $"{currentPatient.FirstName} {currentPatient.LastName} (You)",
                            Selected = true
                        }
                    };
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading form data");
                // Continue without data, will be handled in view
                ViewBag.Doctors = new List<SelectListItem>();
                ViewBag.Patients = new List<SelectListItem>();
            }
        
        }

        private IActionResult RedirectToAppropriatePage()
        {
            if (User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Secretary))
            {
                return RedirectToAction("Manage");
            }
            else if (User.IsInRole(Roles.Doctor))
            {
                return RedirectToAction("MySchedule", "Doctor");
            }
            else
            {
                return RedirectToAction("MyAppointments");
            }
        }

        // GET: /Appointment/All
        [HttpGet]
        [Authorize(Roles = Roles.AdminSecretaryDoctor)]
        public async Task<IActionResult> All([FromQuery]  AppointmentFilterDto filter)
        {
            try
            {
                var appointments = await _appointmentService.GetFilteredAppointmentsAsync(filter, User);
                ViewBag.Filter = filter;
                return View(appointments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading all appointments");
                TempData[TempDataKeys.Error] = "An error occurred while loading appointments.";
                return View(new List<AppointmentDto>());
            }
        }

        // GET: /Appointment/Cancel/{id}
        [HttpGet]
        [Authorize(Roles = Roles.AdminSecretaryDoctorPatient)]
        public async Task<IActionResult> Cancel(Guid id)
        {
            try
            {
                var appointment = await _appointmentService.GetAppointmentByIdAsync(id, User);
                var cancelDto = new CancelAppointmentDto();
                ViewBag.Appointment = appointment;
                return View(cancelDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading cancel form");
                TempData[TempDataKeys.Error] = "An error occurred while loading cancellation form.";
                return RedirectToAction("MyAppointments");
            }
        }

        // POST: /Appointment/Cancel/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roles.AdminSecretaryDoctorPatient)]
        public async Task<IActionResult> Cancel(Guid id, CancelAppointmentDto cancelDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    var appointment = await _appointmentService.GetAppointmentByIdAsync(id, User);
                    ViewBag.Appointment = appointment;
                    return View(cancelDto);
                }

                await _appointmentService.CancelAppointmentAsync(id, User, cancelDto.CancellationReason);
                TempData[TempDataKeys.Success] = AppointmentMessages.CancelledSuccess;
                return RedirectToAction("MyAppointments");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cancelling appointment");
                TempData[TempDataKeys.Error] = "An error occurred while cancelling appointment.";
                return RedirectToAction("MyAppointments");
            }
        }

        // GET: /Appointment/Reschedule/{id}
        [HttpGet]
        [Authorize(Roles = Roles.AdminSecretaryDoctorPatient)]
        public async Task<IActionResult> Reschedule(Guid id)
        {
            try
            {
                var appointment = await _appointmentService.GetAppointmentByIdAsync(id, User);
                var rescheduleDto = new RescheduleAppointmentDto
                {
                    AppointmentId = id,
                    NewAppointmentDate = appointment.AppointmentDate,
                    NewStartTime = appointment.StartTime,
                    NewEndTime = appointment.EndTime
                };

                ViewBag.OriginalAppointment = appointment;
                return View(rescheduleDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading reschedule form");
                TempData[TempDataKeys.Error] = "An error occurred while loading reschedule form.";
                return RedirectToAction("MyAppointments");
            }
        }

        // POST: /Appointment/Reschedule/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roles.AdminSecretaryDoctorPatient)]
        public async Task<IActionResult> Reschedule(Guid id, RescheduleAppointmentDto rescheduleDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    var appointment = await _appointmentService.GetAppointmentByIdAsync(id, User);
                    ViewBag.OriginalAppointment = appointment;
                    return View(rescheduleDto);
                }

                await _appointmentService.RescheduleAppointmentAsync(id, rescheduleDto, User);
                TempData[TempDataKeys.Success] = AppointmentMessages.RescheduledSuccess;
                return RedirectToAction("MyAppointments");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error rescheduling appointment");
                TempData[TempDataKeys.Error] = $"An error occurred while rescheduling: {ex.Message}";
                return RedirectToAction("MyAppointments");
            }
        }

        // POST: /Appointment/Complete/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roles.AdminDoctor)]
        public async Task<IActionResult> Complete(Guid id)
        {
            try
            {
                await _appointmentService.CompleteAppointmentAsync(id, User);
                TempData[TempDataKeys.Success] = AppointmentMessages.CompletedSuccess;
                return RedirectToAction("MyAppointments");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error completing appointment");
                TempData[TempDataKeys.Error] = "An error occurred while completing appointment.";
                return RedirectToAction("MyAppointments");
            }
        }

        // GET: /Appointment/Details/{id}
        [HttpGet]
        [Authorize(Roles = Roles.AdminSecretaryDoctorPatient)]
        public async Task<IActionResult> Details(Guid id)
        {
            try
            {
                var appointment = await _appointmentService.GetAppointmentByIdAsync(id, User);
                return View(appointment);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading appointment details");
                TempData[TempDataKeys.Error] = "An error occurred while loading appointment details.";
                return RedirectToAction("MyAppointments");
            }
        }

        // GET: /Appointment/Manage
        [HttpGet]
        [Authorize(Roles = Roles.AdminSecretary)]
        public async Task<IActionResult> Manage([FromQuery] AppointmentFilterDto filter)
        {
            try
            {
                var appointments = await _appointmentService.GetFilteredAppointmentsAsync(filter, User);
                ViewBag.Filter = filter;
                ViewBag.Doctors = await _doctorService.GetAllDoctorsAsync(User);
                ViewBag.Patients = await _patientService.GetAllPatientsAsync(User);
                return View(appointments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading appointments for management");
                TempData[TempDataKeys.Error] = "An error occurred while loading appointments.";
                return View(new List<AppointmentDto>());
            }
        }

        // GET: /Appointment/Edit/{id}
        [HttpGet]
        [Authorize(Roles = Roles.AdminSecretary)]
        public async Task<IActionResult> Edit(Guid id)
        {
            try
            {
                var appointment = await _appointmentService.GetAppointmentByIdAsync(id, User);
                ViewBag.Doctors = await _doctorService.GetAllDoctorsAsync(User);

                var updateAppointmentDto = new UpdateAppointmentDto
                {
                    DoctorId = appointment.DoctorId,
                    AppointmentDate = appointment.AppointmentDate,
                    StartTime = appointment.StartTime,
                    EndTime = appointment.EndTime,
                    Description = appointment.Description,
                    AppointmentType = Enum.Parse<AppointmentType>(appointment.AppointmentType)
                };

                return View(updateAppointmentDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading appointment for edit");
                TempData[TempDataKeys.Error] = "An error occurred while loading appointment.";
                return RedirectToAction("Manage");
            }
        }

        // POST: /Appointment/Edit/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roles.AdminSecretary)]
        public async Task<IActionResult> Edit(Guid id, UpdateAppointmentDto updateAppointmentDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    ViewBag.Doctors = await _doctorService.GetAllDoctorsAsync(User);
                    return View(updateAppointmentDto);
                }

                // Validate time
                if (updateAppointmentDto.EndTime <= updateAppointmentDto.StartTime)
                {
                    ModelState.AddModelError("EndTime", "End time must be after start time.");
                    ViewBag.Doctors = await _doctorService.GetAllDoctorsAsync(User);
                    return View(updateAppointmentDto);
                }

                await _appointmentService.UpdateAppointmentAsync(id, updateAppointmentDto, User);
                TempData[TempDataKeys.Success] = AppointmentMessages.UpdatedSuccess;
                return RedirectToAction("Manage");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating appointment");
                TempData[TempDataKeys.Error] = $"An error occurred while updating appointment: {ex.Message}";
                ViewBag.Doctors = await _doctorService.GetAllDoctorsAsync(User);
                return View(updateAppointmentDto);
            }
        }

        // GET: /Appointment/Today
        [HttpGet]
        [Authorize(Roles = Roles.AdminSecretaryDoctor)]
        public async Task<IActionResult> Today()
        {
            try
            {
                var appointments = await _appointmentService.GetTodayAppointmentsAsync(User);
                return View(appointments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading today's appointments");
                TempData[TempDataKeys.Error] = "An error occurred while loading today's appointments.";
                return View(new List<AppointmentDto>());
            }
        }

        // GET: /Appointment/Statistics
        [HttpGet]
        [Authorize(Roles = Roles.AdminSecretaryDoctor)]
        public async Task<IActionResult> Statistics()
        {
            try
            {
                var statistics = await _appointmentService.GetAppointmentStatisticsAsync(User);
                return View("Dashboard", statistics);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading appointment statistics");
                TempData[TempDataKeys.Error] = "An error occurred while loading statistics.";
                return View(new AppointmentStatisticsDto());
            }
        }

        // GET: /Appointment/AvailableSlots
        [HttpGet]
        [Authorize(Roles = Roles.AdminSecretaryPatient)]
        public async Task<IActionResult> AvailableSlots(Guid doctorId, DateTime date)
        {
            try
            {
                var slots = await _appointmentService.GetAvailableSlotsAsync(doctorId, date, User);
                var doctor = await _doctorService.GetDoctorByIdAsync(doctorId, User);

                ViewBag.DoctorName = doctor != null ? $"Dr. {doctor.FirstName} {doctor.LastName}" : "Doctor";
                ViewBag.SelectedDate = date;
                ViewBag.DoctorId = doctorId;

                return View(slots);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading available slots");
                TempData[TempDataKeys.Error] = "An error occurred while loading available slots.";
                return View(new List<AppointmentSlotDto>());
            }
        }
    }
}