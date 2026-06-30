using ClinicManagement.Application.Contracts;
using ClinicManagement.Application.DTOs;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.IRepository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicManagement.Web.Controllers
{
    [Authorize]
    public class DoctorController : Controller
    {
        private readonly IDoctorService _doctorService;
        private readonly ILogger<DoctorController> _logger;
        private readonly IGenericRepository<Specialization> _specializationRepo;

        public DoctorController(
            IDoctorService doctorService,
            ILogger<DoctorController> logger,
            IGenericRepository<Specialization> specializationRepo)
        {
            _doctorService = doctorService;
            _logger = logger;
            _specializationRepo = specializationRepo;
        }

        private async Task PopulateSpecializationsAsync()
        {
            var specializations = await _specializationRepo.GetAllAsync();
            ViewBag.Specializations = specializations;
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            await PopulateSpecializationsAsync();
            return View();
        }

        // POST: /Doctor/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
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
                    TempData["Success"] = "Doctor created successfully!";
                    return RedirectToAction("List");
                }

                TempData["Error"] = "Failed to create doctor.";
                await PopulateSpecializationsAsync();
                return View(doctorDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating doctor");
                TempData["Error"] = "An error occurred while creating doctor.";
                await PopulateSpecializationsAsync();
                return View(doctorDto);
            }
        }

        // GET: /Doctor/Edit/{id}
        [HttpGet]
        [Authorize(Roles = "Admin,Doctor")]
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
                TempData["Error"] = "Doctor not found.";
                return RedirectToAction("List");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading doctor for edit: {DoctorId}", id);
                TempData["Error"] = "An error occurred while loading doctor.";
                return RedirectToAction("List");
            }
        }

        // POST: /Doctor/Edit/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Doctor")]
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
                    TempData["Success"] = "Doctor updated successfully!";
                    return RedirectToAction("Details", new { id });
                }

                TempData["Error"] = "Failed to update doctor.";
                await PopulateSpecializationsAsync();
                return View(doctorDto);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Doctor not found for update: {DoctorId}", id);
                TempData["Error"] = "Doctor not found.";
                return RedirectToAction("List");
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized attempt to update doctor: {DoctorId}", id);
                TempData["Error"] = "You are not authorized to update this doctor.";
                return RedirectToAction("Details", new { id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating doctor: {DoctorId}", id);
                TempData["Error"] = "An error occurred while updating doctor.";
                await PopulateSpecializationsAsync();
                return View(doctorDto);
            }
        }

        // GET: /Doctor/Delete/{id}
        [HttpGet]
        [Authorize(Roles = "Admin")]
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
                TempData["Error"] = "Doctor not found.";
                return RedirectToAction("List");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading doctor for delete: {DoctorId}", id);
                TempData["Error"] = "An error occurred while loading doctor.";
                return RedirectToAction("List");
            }
        }

        // POST: /Doctor/Delete/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Delete")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(Guid id)
        {
            try
            {
                await _doctorService.DeleteDoctorAsync(id, User);
                {
                    TempData["Success"] = "Doctor deleted successfully!";
                    return RedirectToAction("List");
                }

                TempData["Error"] = "Failed to delete doctor.";
                return RedirectToAction("Delete", new { id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting doctor: {DoctorId}", id);
                TempData["Error"] = "An error occurred while deleting doctor.";
                return RedirectToAction("Delete", new { id });
            }
        }
        // GET: /Doctor/Profile
        [HttpGet]
        [Authorize(Roles = "Admin,Doctor")]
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
                TempData["Error"] = "Doctor profile not found. Please contact administrator.";
                return RedirectToAction("Index", "Home");
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized access to doctor profile");
                TempData["Error"] = ex.Message;
                return RedirectToAction("AccessDenied", "Account");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading doctor profile");
                TempData["Error"] = "An error occurred while loading your profile.";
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
                TempData["Error"] = "An error occurred while loading doctors list.";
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
                TempData["Error"] = "Doctor not found.";
                return RedirectToAction("List", "Doctor");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading doctor details for ID: {DoctorId}", id);
                TempData["Error"] = "An error occurred while loading doctor details.";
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
                    TempData["Error"] = "Please enter a specialization to search.";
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
                TempData["Error"] = ex.Message;
                return RedirectToAction("List", "Doctor");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching doctors by specialization: {Specialization}", specializationName);
                TempData["Error"] = "An error occurred while searching doctors.";
                return RedirectToAction("List", "Doctor");
            }
        }

        // GET: /Doctor/Available
        [HttpGet]
        [Authorize(Roles = "Admin,Patient")]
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
                TempData["Error"] = ex.Message;
                return RedirectToAction("List", "Doctor");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching available doctors");
                TempData["Error"] = "An error occurred while searching available doctors.";
                return RedirectToAction("List", "Doctor");
            }
        }
    }
}
