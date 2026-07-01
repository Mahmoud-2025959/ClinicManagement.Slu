using ClinicManagement.Application.Contracts;
using ClinicManagement.Application.DTOs;
using ClinicManagement.Domain.Constants;
using ClinicManagement.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace ClinicManagement.Web.Controllers
{
    [Authorize(Roles = Roles.AdminSecretary)]
    public class SecretaryController : Controller
    {
        private readonly IAppointmentService _appointmentService;
        private readonly IPatientService _patientService;
        private readonly IDoctorService _doctorService;
        private readonly ILogger<SecretaryController> _logger;

        public SecretaryController(
            IAppointmentService appointmentService,
            IPatientService patientService,
            IDoctorService doctorService,
            ILogger<SecretaryController> logger)
        {
            _appointmentService = appointmentService;
            _patientService = patientService;
            _doctorService = doctorService;
            _logger = logger;
        }

        // GET: /Secretary/Dashboard
        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            try
            {
                _logger.LogInformation("Loading Secretary Dashboard");
                var appointments = await _appointmentService.GetAllAppointmentsAsync(User);
                var today = DateTime.Today;

                ViewBag.TodayCount = appointments.Count(a => a.AppointmentDate.Date == today);
                ViewBag.TomorrowCount = appointments.Count(a => a.AppointmentDate.Date == today.AddDays(1));
                ViewBag.PendingCount = appointments.Count(a => a.Status == "Scheduled" || a.Status == "Pending");
                ViewBag.CompletedToday = appointments.Count(a => a.AppointmentDate.Date == today && a.IsCompleted);

                try
                {
                    ViewBag.TotalPatients = await _patientService.GetPatientsCountAsync(User);
                }
                catch (Exception)
                {
                    ViewBag.TotalPatients = 0;
                }

                // Get next 5 upcoming appointments today
                var upcomingToday = appointments
                    .Where(a => a.AppointmentDate.Date == today && !a.IsCancelled && !a.IsCompleted && a.StartTime >= DateTime.Now.TimeOfDay)
                    .OrderBy(a => a.StartTime)
                    .Take(5)
                    .ToList();

                return View(upcomingToday);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading Secretary Dashboard");
                TempData[TempDataKeys.Error] = "An error occurred while loading the dashboard.";
                return View(new List<AppointmentDto>());
            }
        }

        // GET: /Secretary/NewAppointment
        [HttpGet]
        public async Task<IActionResult> NewAppointment()
        {
            try
            {
                _logger.LogInformation("Loading New Appointment Form");
                await PopulateDropdownsAsync();
                
                var model = new SecretaryAppointmentViewModel
                {
                    AppointmentDate = DateTime.Today.AddDays(1)
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error preparing new appointment form");
                TempData[TempDataKeys.Error] = "An error occurred while loading the appointment form.";
                return RedirectToAction(nameof(Dashboard));
            }
        }

        // POST: /Secretary/NewAppointment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> NewAppointment(SecretaryAppointmentViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    await PopulateDropdownsAsync();
                    return View(model);
                }

                Guid patientId;

                // 1. Handle Patient Selection/Creation
                if (model.PatientType == "existing")
                {
                    if (!model.SelectedPatientId.HasValue || model.SelectedPatientId.Value == Guid.Empty)
                    {
                        ModelState.AddModelError(nameof(model.SelectedPatientId), "Please select an existing patient.");
                        await PopulateDropdownsAsync();
                        return View(model);
                    }
                    patientId = model.SelectedPatientId.Value;
                }
                else
                {
                    // Create New Patient DTO
                    var createPatientDto = new CreatePatientDto
                    {
                        FirstName = model.FirstName!,
                        LastName = model.LastName!,
                        Email = model.Email!,
                        Phone = model.Phone!,
                        PhoneNumber = model.Phone!,
                        BirthDate = model.BirthDate ?? DateTime.Today.AddYears(-30),
                        Gender = model.Gender ?? "Not Specified",
                        BloodType = model.BloodType ?? "O+",
                        Address = model.Address ?? "Not Specified",
                        Height = model.Height ?? 170,
                        Weight = model.Weight ?? 70,
                        Allergies = model.Allergies ?? string.Empty,
                        MedicalHistory = model.MedicalHistory ?? string.Empty
                    };

                    _logger.LogInformation("Creating new walk-in patient profile");
                    var createdPatient = await _patientService.CreateQuickPatientAsync(createPatientDto, User);
                    patientId = createdPatient.Id;
                }

                // 2. Parse and validate time slot
                if (!TimeSpan.TryParse(model.StartTimeStr, out TimeSpan startTime))
                {
                    ModelState.AddModelError(nameof(model.StartTimeStr), "Invalid appointment start time.");
                    await PopulateDropdownsAsync();
                    return View(model);
                }

                // Default visit length is 30 minutes
                var visitLengthMinutes = 30;
                var endTime = startTime.Add(TimeSpan.FromMinutes(visitLengthMinutes));

                // 3. Create Appointment DTO
                var createAppointmentDto = new CreateAppointmentDto
                {
                    PatientId = patientId,
                    DoctorId = model.DoctorId,
                    AppointmentDate = model.AppointmentDate,
                    StartTime = startTime,
                    EndTime = endTime,
                    AppointmentType = model.AppointmentType ?? AppointmentType.GeneralCheckup,
                    Description = model.Description,
                    Reason = model.Reason
                };

                _logger.LogInformation("Creating appointment for patient {PatientId} with doctor {DoctorId}", patientId, model.DoctorId);
                var createdAppointment = await _appointmentService.CreateAppointmentAsync(createAppointmentDto, User);

                TempData[TempDataKeys.Success] = $"Appointment successfully scheduled! Number: {createdAppointment.AppointmentNumber}";
                return RedirectToAction(nameof(AppointmentList));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating appointment");
                ModelState.AddModelError(string.Empty, ex.Message);
                await PopulateDropdownsAsync();
                return View(model);
            }
        }

        // GET: /Secretary/GetAvailableSlots
        [HttpGet]
        public async Task<IActionResult> GetAvailableSlots(Guid doctorId, DateTime date)
        {
            try
            {
                _logger.LogInformation("Retrieving available slots via AJAX for doctor {DoctorId} on {Date}", doctorId, date);
                var slots = await _appointmentService.GetAvailableSlotsAsync(doctorId, date, User);
                
                // Return simplified model for easier handling in JS
                var result = slots.Select(s => new
                {
                    startTime = s.StartTime.ToString(@"hh\:mm"),
                    endTime = s.EndTime.ToString(@"hh\:mm"),
                    isAvailable = s.IsAvailable
                });

                return Json(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving available slots via AJAX");
                return BadRequest(new { message = "Error loading slots" });
            }
        }

        // GET: /Secretary/AppointmentList
        [HttpGet]
        public async Task<IActionResult> AppointmentList(Guid? doctorId, DateTime? startDate, DateTime? endDate, string? status)
        {
            try
            {
                _logger.LogInformation("Loading Appointment List with filters");
                
                var filter = new AppointmentFilterDto
                {
                    DoctorId = doctorId,
                    StartDate = startDate,
                    EndDate = endDate,
                    Status = status
                };

                var appointments = await _appointmentService.GetFilteredAppointmentsAsync(filter, User);
                
                // Populate doctors for dropdown filter
                var doctors = await _doctorService.GetAllDoctorsAsync(User);
                ViewBag.Doctors = new SelectList(doctors.Select(d => new
                {
                    Id = d.Id,
                    Name = $"Dr. {d.FirstName} {d.LastName}"
                }), "Id", "Name", doctorId);

                ViewBag.SelectedDoctorId = doctorId;
                ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
                ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");
                ViewBag.SelectedStatus = status;

                return View(appointments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading appointment list");
                TempData[TempDataKeys.Error] = "An error occurred while loading appointments list.";
                return View(new List<AppointmentDto>());
            }
        }

        // POST: /Secretary/CancelAppointment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelAppointment(Guid id, string reason)
        {
            try
            {
                _logger.LogInformation("Secretary cancelling appointment {AppointmentId}", id);
                await _appointmentService.CancelAppointmentAsync(id, User, reason ?? "Cancelled by Secretary");
                TempData[TempDataKeys.Success] = SecretaryMessages.AppointmentCancelled;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cancelling appointment");
                TempData[TempDataKeys.Error] = $"Error cancelling appointment: {ex.Message}";
            }

            return RedirectToAction(nameof(AppointmentList));
        }

        private async Task PopulateDropdownsAsync()
        {
            var doctors = await _doctorService.GetAllDoctorsAsync(User);
            ViewBag.Doctors = new SelectList(doctors.Select(d => new
            {
                Id = d.Id,
                Name = $"Dr. {d.FirstName} {d.LastName} - {d.SpecializationName}"
            }), "Id", "Name");

            var patients = await _patientService.GetPatientsAsSelectListAsync(User);
            ViewBag.Patients = patients;
        }
    }

    public class SecretaryAppointmentViewModel
    {
        [Required]
        public string PatientType { get; set; } = "existing"; // "existing" or "new"

        // Existing Patient
        public Guid? SelectedPatientId { get; set; }

        // New Patient Bio Data
        [StringLength(50)]
        public string? FirstName { get; set; }

        [StringLength(50)]
        public string? LastName { get; set; }

        [EmailAddress]
        public string? Email { get; set; }

        [Phone]
        public string? Phone { get; set; }

        [DataType(DataType.Date)]
        public DateTime? BirthDate { get; set; }

        public string? Gender { get; set; }
        public string? BloodType { get; set; }
        public string? Address { get; set; }
        public decimal? Height { get; set; }
        public decimal? Weight { get; set; }
        public string? Allergies { get; set; }
        public string? MedicalHistory { get; set; }

        // Appointment Details
        [Required(ErrorMessage = "Please select a doctor.")]
        public Guid DoctorId { get; set; }

        [Required(ErrorMessage = "Please select a date.")]
        [DataType(DataType.Date)]
        public DateTime AppointmentDate { get; set; }

        [Required(ErrorMessage = "Please select a time slot.")]
        public string StartTimeStr { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Visit Reason")]
        public string Reason { get; set; } = string.Empty;

        public Domain.Enums.AppointmentType? AppointmentType { get; set; } = Domain.Enums.AppointmentType.GeneralCheckup;
        public string? Description { get; set; }
    }
}
