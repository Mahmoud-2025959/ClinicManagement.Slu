using ClinicManagement.Application.Contracts;
using ClinicManagement.Application.DTOs;
using ClinicManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ClinicManagement.Web.Controllers
{
    [Authorize]
    public class DoctorController : Controller
    {
        private readonly IDoctorService _doctorService;
        private readonly ILogger<DoctorController> _logger;

        public DoctorController(
            IDoctorService doctorService,
            ILogger<DoctorController> logger)
        {
            _doctorService = doctorService;
            _logger = logger;
        }

        private async Task PopulateSpecializationsAsync()
        {
            ViewBag.Specializations = await _doctorService.GetSpecializationsSelectListAsync();
        }

        [HttpGet]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> Create()
        {
            await PopulateSpecializationsAsync();
            return View();
        }

        // POST: /Doctor/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> Create(CreateDoctorDto doctorDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    await PopulateSpecializationsAsync();
                    return View(doctorDto);
                }

                var result = await _doctorService.CreateDoctorAsync(doctorDto,User);

                if (result!=null)
                {
                    TempData[TempDataKeys.Success] = DoctorMessages.CreatedSuccess;
                    return RedirectToAction("List");
                }

                TempData[TempDataKeys.Error] = "Failed to create doctor.";
                await PopulateSpecializationsAsync();
                return View(doctorDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating doctor");
                TempData[TempDataKeys.Error] = "An error occurred while creating doctor.";
                await PopulateSpecializationsAsync();
                return View(doctorDto);
            }
        }

        // GET: /Doctor/CreateMyProfile
        [HttpGet]
        [Authorize(Roles = Roles.Doctor)]
        public async Task<IActionResult> CreateMyProfile()
        {
            await PopulateSpecializationsAsync();
            return View();
        }

        // POST: /Doctor/CreateMyProfile
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roles.Doctor)]
        public async Task<IActionResult> CreateMyProfile(CreateDoctorDto doctorDto)
        {
            try
            {
                doctorDto.Email = User.FindFirstValue(ClaimTypes.Email) ?? "";
                doctorDto.Password = "TempPass123!";
                doctorDto.ConfirmPassword = doctorDto.Password;

                var result = await _doctorService.CreateMyProfileAsync(doctorDto, User);

                TempData[TempDataKeys.Success] = "Doctor profile created successfully!";
                return RedirectToAction("Profile", "Account");
            }
            catch (InvalidOperationException ex)
            {
                TempData[TempDataKeys.Error] = ex.Message;
                await PopulateSpecializationsAsync();
                return View(doctorDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating doctor profile via self-service");
                TempData[TempDataKeys.Error] = "An error occurred while creating your profile.";
                await PopulateSpecializationsAsync();
                return View(doctorDto);
            }
        }

        // GET: /Doctor/Edit/{id}
        [HttpGet]
        [Authorize(Roles = Roles.AdminDoctor)]
        public async Task<IActionResult> Edit(Guid id)
        {
            try
            {
                var doctorDto = await _doctorService.GetDoctorByIdAsync(id,User);
                await PopulateSpecializationsAsync();
                return View(doctorDto);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Doctor not found for edit: {DoctorId}", id);
                TempData[TempDataKeys.Error] = DoctorMessages.NotFound;
                return RedirectToAction("List");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading doctor for edit: {DoctorId}", id);
                TempData[TempDataKeys.Error] = "An error occurred while loading doctor.";
                return RedirectToAction("List");
            }
        }

        // POST: /Doctor/Edit/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roles.AdminDoctor)]
        public async Task<IActionResult> Edit(Guid id, DoctorDto doctorDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    
                    foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
                    {
                        _logger.LogWarning("ModelState Error: {ErrorMessage}", error.ErrorMessage);
                    }

                    _logger.LogWarning("ModelState is invalid for doctor update. Errors: {ErrorCount}",
                        ModelState.ErrorCount);

                    await PopulateSpecializationsAsync();
                    return View(doctorDto);
                }

                var success = await _doctorService.UpdateDoctorAsync(id, doctorDto, User);
                if (success)
                {
                    TempData[TempDataKeys.Success] = DoctorMessages.UpdatedSuccess;
                    return RedirectToAction("Details", new { id });
                }

                TempData[TempDataKeys.Error] = "Failed to update doctor.";
                await PopulateSpecializationsAsync();
                return View(doctorDto);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Doctor not found for update: {DoctorId}", id);
                TempData[TempDataKeys.Error] = DoctorMessages.NotFound;
                return RedirectToAction("List");
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized attempt to update doctor: {DoctorId}", id);
                TempData[TempDataKeys.Error] = DoctorMessages.NotAuthorized;
                return RedirectToAction("Details", new { id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating doctor: {DoctorId}", id);
                TempData[TempDataKeys.Error] = "An error occurred while updating doctor.";
                await PopulateSpecializationsAsync();
                return View(doctorDto);
            }
        }

        // GET: /Doctor/Delete/{id}
        [HttpGet]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> Delete(Guid id)
        {
            try
            {
                var doctorDto = await _doctorService.GetDoctorByIdAsync(id, User);
                return View(doctorDto);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Doctor not found for delete: {DoctorId}", id);
                TempData[TempDataKeys.Error] = DoctorMessages.NotFound;
                return RedirectToAction("List");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading doctor for delete: {DoctorId}", id);
                TempData[TempDataKeys.Error] = "An error occurred while loading doctor.";
                return RedirectToAction("List");
            }
        }

        // POST: /Doctor/Delete/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Delete")]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> DeleteConfirmed(Guid id)
        {
            try
            {
                await _doctorService.DeleteDoctorAsync(id, User);
                {
                    TempData[TempDataKeys.Success] = DoctorMessages.DeletedSuccess;
                    return RedirectToAction("List");
                }

                TempData[TempDataKeys.Error] = "Failed to delete doctor.";
                return RedirectToAction("Delete", new { id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting doctor: {DoctorId}", id);
                TempData[TempDataKeys.Error] = "An error occurred while deleting doctor.";
                return RedirectToAction("Delete", new { id });
            }
        }
        // GET: /Doctor/Profile
        [HttpGet]
        [Authorize(Roles = Roles.AdminDoctor)]
        public async Task<IActionResult> Profile()
        {
            try
            {
                _logger.LogInformation("Loading doctor profile page");

                var doctorDto = await _doctorService.GetCurrentDoctorAsync(User);
                return View(doctorDto);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Doctor profile not found");
                TempData[TempDataKeys.Error] = DoctorMessages.ProfileNotFound;
                return RedirectToAction("Index", "Home");
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized access to doctor profile");
                TempData[TempDataKeys.Error] = ex.Message;
                return RedirectToAction("AccessDenied", "Account");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading doctor profile");
                TempData[TempDataKeys.Error] = "An error occurred while loading your profile.";
                return RedirectToAction("Index", "Home");
            }
        }

        // GET: /Doctor/List
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> List()
        {
            try
            {
                _logger.LogInformation("Loading doctors list");

                var doctors = await _doctorService.GetAllDoctorsAsync(User);
                return View(doctors);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading doctors list");
                TempData[TempDataKeys.Error] = "An error occurred while loading doctors list.";
                return RedirectToAction("Index", "Home");
            }
        }

        // GET: /Doctor/Details/{id}
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Details(Guid id)
        {
            try
            {
                _logger.LogInformation("Loading doctor details for ID: {DoctorId}", id);

                var doctorDto = await _doctorService.GetDoctorByIdAsync(id, User);
                return View(doctorDto);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Doctor not found with ID: {DoctorId}", id);
                TempData[TempDataKeys.Error] = DoctorMessages.NotFound;
                return RedirectToAction("List", "Doctor");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading doctor details for ID: {DoctorId}", id);
                TempData[TempDataKeys.Error] = "An error occurred while loading doctor details.";
                return RedirectToAction("List", "Doctor");
            }
        }

        // GET: /Doctor/Search
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Search(string specializationName)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(specializationName))
                {
                    _logger.LogWarning("Empty specialization provided for doctor search");
                    TempData[TempDataKeys.Error] = DoctorMessages.EnterSpecialization;
                    return RedirectToAction("List", "Doctor");
                }

                _logger.LogInformation("Searching doctors by specialization: {Specialization}", specializationName);

                var doctors = await _doctorService.GetDoctorsBySpecialtyAsync(specializationName, User);
                ViewBag.SearchSpecializationName = specializationName;

                return View("List", doctors);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid specialization for doctor search: {Specialization}", specializationName);
                TempData[TempDataKeys.Error] = ex.Message;
                return RedirectToAction("List", "Doctor");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching doctors by specialization: {Specialization}", specializationName);
                TempData[TempDataKeys.Error] = "An error occurred while searching doctors.";
                return RedirectToAction("List", "Doctor");
            }
        }

        // GET: /Doctor/Available
        [HttpGet]
        [Authorize(Roles = Roles.AdminPatient)]
        public async Task<IActionResult> Available(DateTime? date, string time)
        {
            try
            {
                var searchDate = date ?? DateTime.Today.AddDays(1);
                var searchTime = string.IsNullOrEmpty(time) ? new TimeSpan(9, 0, 0) : TimeSpan.Parse(time);

                _logger.LogInformation("Searching available doctors for date: {Date} and time: {Time}",
                    searchDate.ToShortDateString(), searchTime);

                var doctors = await _doctorService.GetAvailableDoctorsAsync(searchDate, searchTime);

                ViewBag.SearchDate = searchDate;
                ViewBag.SearchTime = searchTime.ToString(@"hh\:mm");

                return View(doctors);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid date/time for available doctors search");
                TempData[TempDataKeys.Error] = ex.Message;
                return RedirectToAction("List", "Doctor");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching available doctors");
                TempData[TempDataKeys.Error] = "An error occurred while searching available doctors.";
                return RedirectToAction("List", "Doctor");
            }
        }
    }
}
