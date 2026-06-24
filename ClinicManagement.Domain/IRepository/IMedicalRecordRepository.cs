using ClinicManagement.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Domain.IRepository
{
    public interface IMedicalRecordRepository : IGenericRepository<MedicalRecord>
    {
        Task<IEnumerable<MedicalRecord>> GetMedicalRecordsByPatientAsync(Guid patientId);
        Task<IEnumerable<MedicalRecord>> GetMedicalRecordsByDoctorAsync(Guid doctorId);
        Task<MedicalRecord> GetMedicalRecordWithDetailsAsync(Guid id);
        Task<IEnumerable<MedicalRecord>> GetMedicalRecordsByDateRangeAsync(Guid patientId, DateTime startDate, DateTime endDate);
    }
}
