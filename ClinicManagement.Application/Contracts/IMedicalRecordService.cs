using ClinicManagement.Application.DTOs;
using System.Security.Claims;

namespace ClinicManagement.Application.Contracts
{
    public interface IMedicalRecordService
    {
        Task<MedicalRecordDto> GetRecordByIdAsync(Guid id, ClaimsPrincipal user);
        Task<IEnumerable<MedicalRecordDto>> GetAllRecordsAsync(ClaimsPrincipal user);
        Task<IEnumerable<MedicalRecordDto>> GetRecordsByPatientAsync(Guid patientId, ClaimsPrincipal user);
        Task<IEnumerable<MedicalRecordDto>> GetRecordsByDoctorAsync(Guid doctorId, ClaimsPrincipal user);
        Task<IEnumerable<MedicalRecordDto>> GetRecordsByDateRangeAsync(Guid patientId, DateTime startDate, DateTime endDate, ClaimsPrincipal user);
        Task<MedicalRecordDto> CreateRecordAsync(CreateMedicalRecordDto dto, ClaimsPrincipal user);
        Task UpdateRecordAsync(Guid id, UpdateMedicalRecordDto dto, ClaimsPrincipal user);
        Task DeleteRecordAsync(Guid id, ClaimsPrincipal user);
        Task<int> GetRecordsCountAsync(ClaimsPrincipal user);
    }
}
