using AutoMapper;
using ClinicManagement.Application.Contracts;
using ClinicManagement.Application.DTOs;
using ClinicManagement.Domain.Constants;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.IRepository;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace ClinicManagement.Application.Services
{
    public class MedicalRecordService : IMedicalRecordService
    {
        private readonly IMedicalRecordRepository _recordRepository;
        private readonly IPatientRepository _patientRepository;
        private readonly IDoctorRepository _doctorRepository;
        private readonly IApplicationUserManager _userManager;
        private readonly IMapper _mapper;
        private readonly ILogger<MedicalRecordService> _logger;

        public MedicalRecordService(
            IMedicalRecordRepository recordRepository,
            IPatientRepository patientRepository,
            IDoctorRepository doctorRepository,
            IApplicationUserManager userManager,
            IMapper mapper,
            ILogger<MedicalRecordService> logger)
        {
            _recordRepository = recordRepository;
            _patientRepository = patientRepository;
            _doctorRepository = doctorRepository;
            _userManager = userManager;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<MedicalRecordDto> GetRecordByIdAsync(Guid id, ClaimsPrincipal user)
        {
            try
            {
                var record = await _recordRepository.GetMedicalRecordWithDetailsAsync(id);
                if (record == null)
                    throw new KeyNotFoundException(ExceptionMessages.MedicalRecordNotFound);

                return _mapper.Map<MedicalRecordDto>(record);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting medical record {Id}", id);
                throw;
            }
        }

        public async Task<IEnumerable<MedicalRecordDto>> GetAllRecordsAsync(ClaimsPrincipal user)
        {
            try
            {
                var records = await _recordRepository.GetAllAsync();
                return _mapper.Map<IEnumerable<MedicalRecordDto>>(records);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all medical records");
                throw;
            }
        }

        public async Task<IEnumerable<MedicalRecordDto>> GetRecordsByPatientAsync(Guid patientId, ClaimsPrincipal user)
        {
            try
            {
                var records = await _recordRepository.GetMedicalRecordsByPatientAsync(patientId);
                return _mapper.Map<IEnumerable<MedicalRecordDto>>(records);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting records for patient {PatientId}", patientId);
                throw;
            }
        }

        public async Task<IEnumerable<MedicalRecordDto>> GetRecordsByDoctorAsync(Guid doctorId, ClaimsPrincipal user)
        {
            try
            {
                var records = await _recordRepository.GetMedicalRecordsByDoctorAsync(doctorId);
                return _mapper.Map<IEnumerable<MedicalRecordDto>>(records);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting records for doctor {DoctorId}", doctorId);
                throw;
            }
        }

        public async Task<IEnumerable<MedicalRecordDto>> GetRecordsByDateRangeAsync(Guid patientId, DateTime startDate, DateTime endDate, ClaimsPrincipal user)
        {
            try
            {
                var records = await _recordRepository.GetMedicalRecordsByDateRangeAsync(patientId, startDate, endDate);
                return _mapper.Map<IEnumerable<MedicalRecordDto>>(records);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting records by date range for patient {PatientId}", patientId);
                throw;
            }
        }

        public async Task<MedicalRecordDto> CreateRecordAsync(CreateMedicalRecordDto dto, ClaimsPrincipal user)
        {
            try
            {
                var patient = await _patientRepository.GetPatientWithDetailsAsync(dto.PatientId);
                if (patient == null)
                    throw new KeyNotFoundException(ExceptionMessages.PatientNotFound);

                var currentUserId = GetCurrentUserId(user);
                if (currentUserId == null)
                    throw new UnauthorizedAccessException(ExceptionMessages.UserNotFound);

                var doctor = await _doctorRepository.GetByUserIdAsync(currentUserId.Value);
                if (doctor != null)
                    dto.DoctorId = doctor.Id;

                var record = _mapper.Map<MedicalRecord>(dto);
                record.CreatedAt = DateTime.UtcNow;

                await _recordRepository.AddAsync(record);
                await _recordRepository.SaveChangesAsync();

                _logger.LogInformation("Medical record {Id} created for patient {PatientId}", record.Id, dto.PatientId);

                return await GetRecordByIdAsync(record.Id, user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating medical record for patient {PatientId}", dto.PatientId);
                throw;
            }
        }

        public async Task UpdateRecordAsync(Guid id, UpdateMedicalRecordDto dto, ClaimsPrincipal user)
        {
            try
            {
                var record = await _recordRepository.GetByIdAsync(id);
                if (record == null)
                    throw new KeyNotFoundException(ExceptionMessages.MedicalRecordNotFound);

                _mapper.Map(dto, record);
                record.UpdatedAt = DateTime.UtcNow;

                _recordRepository.Update(record);
                await _recordRepository.SaveChangesAsync();

                _logger.LogInformation("Medical record {Id} updated", id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating medical record {Id}", id);
                throw;
            }
        }

        public async Task DeleteRecordAsync(Guid id, ClaimsPrincipal user)
        {
            try
            {
                var record = await _recordRepository.GetByIdAsync(id);
                if (record == null)
                    throw new KeyNotFoundException(ExceptionMessages.MedicalRecordNotFound);

                _recordRepository.Remove(record);
                await _recordRepository.SaveChangesAsync();

                _logger.LogInformation("Medical record {Id} deleted", id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting medical record {Id}", id);
                throw;
            }
        }

        public async Task<int> GetRecordsCountAsync(ClaimsPrincipal user)
        {
            return await _recordRepository.CountAsync();
        }

        private Guid? GetCurrentUserId(ClaimsPrincipal user)
        {
            var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? user.FindFirst("sub")?.Value;

            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
                return null;

            return userId;
        }
    }
}
