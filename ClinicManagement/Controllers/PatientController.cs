using ClinicManagement.Application.Contracts;
using ClinicManagement.Application.DTOs;
using ClinicManagement.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;


namespace ClinicManagement.Controllers
{

    [Authorize(Roles = "Admin,Doctor,Patient")]
    public class PatientController : Controller
    {
        private readonly IPatientService _patientService;
        private readonly ILogger<PatientController> _logger;
        private readonly IDoctorService _doctorService;
        private readonly IAppointmentService _appointmentService;
        private readonly IMedicalRecordService _medicalRecordService;

        public PatientController(IPatientService patientService, ILogger<PatientController> logger,
            IDoctorService doctorService, IAppointmentService appointmentService,
            IMedicalRecordService medicalRecordService)
        {
            _patientService = patientService;
            _logger = logger;
            _doctorService = doctorService;
            _appointmentService = appointmentService;
            _medicalRecordService = medicalRecordService;
        }

        // GET: /Patient/Profile
        [HttpGet]

        public async Task<IActionResult> Profile()
        {
            try
            {
                var patientDto = await _patientService.GetCurrentPatientAsync(User);

                if (patientDto == null)
                {
                    TempData["Warning"] = "Please create your patient profile first.";
                    return RedirectToAction("Create");
                }

                var appointments = await _appointmentService.GetCurrentUserAppointmentsAsync(User);
                var allAppointments = appointments?.ToList() ?? new List<AppointmentDto>();
                ViewBag.TotalAppointments = allAppointments.Count;
                ViewBag.UpcomingAppointments = allAppointments.Count(a => !a.IsCancelled && !a.IsCompleted);
                ViewBag.CompletedAppointments = allAppointments.Count(a => a.IsCompleted);
                ViewBag.MedicalRecordsCount = await _medicalRecordService.GetRecordsCountAsync(User);

                return View(patientDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading patient profile");
                TempData["Error"] = "An error occurred while loading your profile.";
                return RedirectToAction("Create");
            }
        }

        // GET: /Patient/Create
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // POST: /Patient/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreatePatientDto createPatientDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = string.Join(" | ", ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage));
                    _logger.LogWarning("Create patient validation failed: {Errors}", errors);
                    TempData["Error"] = $"Validation errors: {errors}";
                    return View(createPatientDto);
                }

                var patientDto = await _patientService.CreatePatientAsync(createPatientDto, User);

                TempData["Success"] = "Patient profile created successfully!";
                return RedirectToAction("List");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating patient profile");
                TempData["Error"] = "An error occurred while creating profile.";
                return View(createPatientDto);
            }
        }

        // GET: /Patient/Edit
        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            try
            {
                var patientDto = await _patientService.GetCurrentPatientAsync(User);
                if (patientDto == null)
                {
                    TempData["Warning"] = "Please create your patient profile first.";
                    return RedirectToAction("Create");
                }

                var updatePatientDto = new UpdatePatientDto
                {
                    BloodType = patientDto.BloodType,
                    Height = patientDto.Height,
                    Weight = patientDto.Weight,
                    MedicalHistory = patientDto.MedicalHistory,
                    InsuranceProvider = patientDto.InsuranceProvider,
                    InsurancePolicyNumber = patientDto.InsurancePolicyNumber,
                    EmergencyContactPhone = patientDto.EmergencyContactPhone
                };
                return View(updatePatientDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading patient edit form");
                TempData["Error"] = "An error occurred while loading edit form.";
                return RedirectToAction("Profile");
            }
        }

        // POST: /Patient/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(UpdatePatientDto updatePatientDto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return View(updatePatientDto);

                var patientDto = await _patientService.GetCurrentPatientAsync(User);
                await _patientService.UpdatePatientAsync(patientDto.Id, updatePatientDto, User);

                TempData["Success"] = "Patient profile updated successfully!";
                return RedirectToAction("Profile");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating patient profile");
                TempData["Error"] = "An error occurred while updating profile.";
                return View(updatePatientDto);
            }
        }

        // GET: /Patient/List
        [HttpGet]
        [Authorize(Roles = "Admin,Doctor")] 
        public async Task<IActionResult> List()
        {
            try
            {
                var patients = await _patientService.GetAllPatientsAsync(User);
                return View(patients);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading patients list");
                TempData["Error"] = "An error occurred while loading patients list.";
                return View(new List<PatientDto>());
            }
        }

        // GET: /Patient/Search
        [HttpGet]
        [Authorize(Roles = "Admin,Doctor")]  
        public async Task<IActionResult> Search(string searchTerm)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(searchTerm))
                {
                    TempData["Error"] = "Please enter a search term.";
                    return RedirectToAction("List");
                }

                var patients = await _patientService.SearchPatientsAsync(searchTerm, User);
                ViewBag.SearchTerm = searchTerm;
                return View("List", patients);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching patients");
                TempData["Error"] = "An error occurred while searching patients.";
                return RedirectToAction("List");
            }
        }

        // GET: /Patient/Details/{id}
        [HttpGet]
        [Authorize(Roles = "Admin,Doctor")]  
        public async Task<IActionResult> Details(Guid id)
        {
            try
            {
                var patientDto = await _patientService.GetPatientByIdAsync(id, User);
                var medicalRecords = await _medicalRecordService.GetRecordsByPatientAsync(id, User);
                ViewBag.MedicalRecords = medicalRecords;
                return View(patientDto);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Patient not found: {PatientId}", id);
                TempData["Error"] = "Patient not found.";
                return RedirectToAction("Index");
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized access to patient: {PatientId}", id);
                TempData["Error"] = "You are not authorized to view this patient.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading patient details: {PatientId}", id);
                TempData["Error"] = "An error occurred while loading patient details.";
                return RedirectToAction("Index");
            }
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Secretary,Patient")]
        public async Task<IActionResult> Book(CreateAppointmentDto createAppointmentDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    TempData["Warning"] = "Please correct the errors in the booking form.";
                    return RedirectToAction("Book", "Appointment");
                }

                // معالجة مختلفة حسب نوع المستخدم
                if (User.IsInRole("Admin") || User.IsInRole("Secretary"))
                {
                    await HandleAdminBookingAsync(createAppointmentDto);
                }
                else if (User.IsInRole("Patient"))
                {
                    await HandlePatientBookingAsync(createAppointmentDto);
                }

                var appointmentDto = await _appointmentService.CreateAppointmentAsync(createAppointmentDto, User);

                TempData["Success"] = "Appointment booked successfully!";
                return RedirectToAppropriatePage();
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("Patient profile not found"))
            {
                // تحويل المستخدم لإنشاء profile
                TempData["BookingData"] = System.Text.Json.JsonSerializer.Serialize(createAppointmentDto);
                TempData["Warning"] = "Please complete your patient profile before booking an appointment.";
                return RedirectToAction("CreateProfile", "Patient");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error booking appointment");
                TempData["Error"] = $"An error occurred while booking appointment: {ex.Message}";
                return RedirectToAction("Book", "Appointment");
            }
        }// GET: /Patient/CreateProfile
        [HttpGet]
        [Authorize(Roles = "Admin,Patient")]
        public async Task<IActionResult> CreateProfile()
        {
            try
            {

                var existingPatient = await _patientService.GetCurrentPatientAsync(User);
                if (existingPatient != null)
                {
                    TempData["Info"] = "You already have a patient profile.";
                    return RedirectToAction("Details", new { id = existingPatient.Id });
                }

                var createPatientDto = new CreatePatientDto
                {
                    Email = User.FindFirstValue(ClaimTypes.Email),
                    Phone = User.FindFirstValue(ClaimTypes.MobilePhone),
                    FirstName = User.FindFirstValue(ClaimTypes.GivenName) ?? "Admin",
                    LastName = User.FindFirstValue(ClaimTypes.Surname) ?? "User"
                };

                return View(createPatientDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading patient profile creation form");
                TempData["Error"] = "An error occurred while loading the form.";
                return RedirectToAction("Index", "Home");
            }
        }

        // POST: /Patient/CreateProfile
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateProfile(CreatePatientDto createPatientDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return View(createPatientDto);
                }

                var patientDto = await _patientService.CreatePatientForCurrentUserAsync(createPatientDto, User);

                TempData["Success"] = "Profile created successfully! You can now book appointments.";

                if (TempData["BookingData"] != null)
                {
                    var bookingDataJson = TempData["BookingData"].ToString();
                    if (!string.IsNullOrEmpty(bookingDataJson))
                    {
                        var bookingData = System.Text.Json.JsonSerializer.Deserialize<CreateAppointmentDto>(bookingDataJson);
                        return RedirectToAction("Book", "Appointment", new
                        {
                            doctorId = bookingData.DoctorId
                        });
                    }
                }

                return RedirectToAction("Details", new { id = patientDto.Id });
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("already exists"))
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction("Details");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating patient profile");
                TempData["Error"] = $"An error occurred while creating profile: {ex.Message}";
                return View(createPatientDto);
            }
        }
        private async Task HandleAdminBookingAsync(CreateAppointmentDto createAppointmentDto)
        {
            if (createAppointmentDto.PatientId == Guid.Empty)
            {
                throw new ArgumentException("Please select a patient for the appointment.");
            }
        }

        // POST: /Patient/Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(Guid id)
        {
            try
            {
                await _patientService.DeletePatientAsync(id, User);
                TempData["Success"] = "Patient deleted successfully!";
            }
            catch (KeyNotFoundException)
            {
                TempData["Error"] = "Patient not found.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            catch (UnauthorizedAccessException)
            {
                TempData["Error"] = "You are not authorized to delete patients.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting patient {PatientId}", id);
                TempData["Error"] = "An error occurred while deleting the patient.";
            }

            return RedirectToAction("List");
        }

        private async Task HandlePatientBookingAsync(CreateAppointmentDto createAppointmentDto)
        {
            var patientDto = await _patientService.GetCurrentPatientAsync(User);

            if (patientDto == null)
            {
                throw new InvalidOperationException("Patient profile not found. Please complete your profile before booking an appointment.");
            }

            createAppointmentDto.PatientId = patientDto.Id;
        }

        private async Task LoadViewDataAsync()
        {
            ViewBag.Doctors = await _doctorService.GetAllDoctorsAsync(User);

            if (User.IsInRole("Admin") || User.IsInRole("Secretary"))
            {
                ViewBag.Patients = await _patientService.GetAllPatientsAsync(User);
            }
        }

        private IActionResult RedirectToAppropriatePage()
        {
            if (User.IsInRole("Admin") || User.IsInRole("Secretary"))
            {
                return RedirectToAction("Manage");
            }
            else
            {
                return RedirectToAction("MyAppointments");
            }
        }
    }
}