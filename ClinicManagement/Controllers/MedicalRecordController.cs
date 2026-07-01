using ClinicManagement.Application.Contracts;
using ClinicManagement.Application.DTOs;
using ClinicManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicManagement.Controllers
{
    [Authorize]
    public class MedicalRecordController : Controller
    {
        private readonly IMedicalRecordService _medicalRecordService;
        private readonly IPatientService _patientService;
        private readonly ILogger<MedicalRecordController> _logger;

        public MedicalRecordController(
            IMedicalRecordService medicalRecordService,
            IPatientService patientService,
            ILogger<MedicalRecordController> logger)
        {
            _medicalRecordService = medicalRecordService;
            _patientService = patientService;
            _logger = logger;
        }

        // GET: /MedicalRecord
        [Authorize(Policy = Policies.MedicalRecordView)]
        public async Task<IActionResult> Index(Guid? patientId)
        {
            try
            {
                IEnumerable<MedicalRecordDto> records;

                if (patientId.HasValue)
                {
                    records = await _medicalRecordService.GetRecordsByPatientAsync(patientId.Value, User);
                    ViewBag.PatientId = patientId.Value;
                }
                else
                {
                    records = await _medicalRecordService.GetAllRecordsAsync(User);
                }

                return View(records);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading medical records");
                TempData[TempDataKeys.Error] = "An error occurred while loading medical records.";
                return RedirectToAction("Index", "Home");
            }
        }

        // GET: /MedicalRecord/Details/{id}
        [Authorize(Policy = Policies.MedicalRecordView)]
        public async Task<IActionResult> Details(Guid id)
        {
            try
            {
                var record = await _medicalRecordService.GetRecordByIdAsync(id, User);
                if (record == null)
                {
                    TempData[TempDataKeys.Error] = MedicalRecordMessages.NotFound;
                    return RedirectToAction(nameof(Index));
                }

                return View(record);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading medical record {Id}", id);
                TempData[TempDataKeys.Error] = "An error occurred while loading the medical record.";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: /MedicalRecord/Create
        [Authorize(Policy = Policies.MedicalRecordCreate)]
        public async Task<IActionResult> Create(Guid? patientId)
        {
            try
            {
                var viewModel = new CreateMedicalRecordDto
                {
                    RecordDate = DateTime.Today,
                    Temperature = 37,
                    BloodPressureSystolic = 120,
                    BloodPressureDiastolic = 80,
                    HeartRate = 72
                };

                if (patientId.HasValue)
                {
                    viewModel.PatientId = patientId.Value;
                    var patient = await _patientService.GetPatientByIdAsync(patientId.Value, User);
                    ViewBag.PatientName = patient != null ? $"{patient.FirstName} {patient.LastName}" : "";
                }

                ViewBag.Patients = await _patientService.GetPatientsAsSelectListAsync(User);
                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading create form");
                TempData[TempDataKeys.Error] = "An error occurred while loading the form.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: /MedicalRecord/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Policies.MedicalRecordCreate)]
        public async Task<IActionResult> Create(CreateMedicalRecordDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    ViewBag.Patients = await _patientService.GetPatientsAsSelectListAsync(User);
                    return View(dto);
                }

                var record = await _medicalRecordService.CreateRecordAsync(dto, User);
                TempData[TempDataKeys.Success] = MedicalRecordMessages.CreatedSuccess;
                return RedirectToAction(nameof(Details), new { id = record.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating medical record");
                TempData[TempDataKeys.Error] = ex.Message;
                ViewBag.Patients = await _patientService.GetPatientsAsSelectListAsync(User);
                return View(dto);
            }
        }

        // GET: /MedicalRecord/Edit/{id}
        [Authorize(Policy = Policies.MedicalRecordEdit)]
        public async Task<IActionResult> Edit(Guid id)
        {
            try
            {
                var record = await _medicalRecordService.GetRecordByIdAsync(id, User);
                if (record == null)
                {
                    TempData[TempDataKeys.Error] = MedicalRecordMessages.NotFound;
                    return RedirectToAction(nameof(Index));
                }

                var dto = new UpdateMedicalRecordDto
                {
                    Diagnosis = record.Diagnosis,
                    Symptoms = record.Symptoms,
                    Treatment = record.Treatment,
                    Prescription = record.Prescription,
                    Notes = record.Notes,
                    LabResults = record.LabResults,
                    ImagingResults = record.ImagingResults,
                    Temperature = record.Temperature,
                    BloodPressureSystolic = record.BloodPressureSystolic,
                    BloodPressureDiastolic = record.BloodPressureDiastolic,
                    HeartRate = record.HeartRate,
                    FollowUpRequired = record.FollowUpRequired,
                    FollowUpDate = record.FollowUpDate
                };

                ViewBag.PatientName = record.PatientName;
                ViewBag.RecordDate = record.FormattedDate;
                return View(dto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading edit form for record {Id}", id);
                TempData[TempDataKeys.Error] = "An error occurred while loading the edit form.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: /MedicalRecord/Edit/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Policies.MedicalRecordEdit)]
        public async Task<IActionResult> Edit(Guid id, UpdateMedicalRecordDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return View(dto);

                await _medicalRecordService.UpdateRecordAsync(id, dto, User);
                TempData[TempDataKeys.Success] = MedicalRecordMessages.UpdatedSuccess;
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating medical record {Id}", id);
                TempData[TempDataKeys.Error] = ex.Message;
                return View(dto);
            }
        }

        // POST: /MedicalRecord/Delete/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = Policies.MedicalRecordManage)]
        public async Task<IActionResult> Delete(Guid id)
        {
            try
            {
                await _medicalRecordService.DeleteRecordAsync(id, User);
                TempData[TempDataKeys.Success] = MedicalRecordMessages.DeletedSuccess;
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting medical record {Id}", id);
                TempData[TempDataKeys.Error] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }
    }
}
