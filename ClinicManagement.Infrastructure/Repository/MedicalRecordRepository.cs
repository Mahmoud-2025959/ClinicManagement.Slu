using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.IRepository;
using ClinicManagement.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Infrastructure.Repository
{
    public class MedicalRecordRepository : GenericRepository<MedicalRecord>, IMedicalRecordRepository
    {
        public MedicalRecordRepository(AppDbContext context, ILogger<GenericRepository<MedicalRecord>> logger) : 
            base(context, logger)
        {
        }

        public async Task<IEnumerable<MedicalRecord>> GetMedicalRecordsByPatientAsync(Guid patientId)
        {
            return await _context.MedicalRecords
                .Include(m => m.Patient)
                    .ThenInclude(p => p.User)
                .Include(m => m.Doctor)
                    .ThenInclude(d => d.User)
                .Include(m => m.Appointment)
                .AsSplitQuery()
                .Where(m => m.PatientId == patientId)
                .OrderByDescending(m => m.RecordDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<MedicalRecord>> GetMedicalRecordsByDoctorAsync(Guid doctorId)
        {
            return await _context.MedicalRecords
                .Include(m => m.Patient)
                    .ThenInclude(p => p.User)
                .Include(m => m.Doctor)
                    .ThenInclude(d => d.User)
                .AsSplitQuery()
                .Where(m => m.DoctorId == doctorId)
                .OrderByDescending(m => m.RecordDate)
                .ToListAsync();
        }

        public async Task<MedicalRecord> GetMedicalRecordWithDetailsAsync(Guid id)
        {
            return await _context.MedicalRecords
                .Include(m => m.Patient)
                    .ThenInclude(p => p.User)
                .Include(m => m.Doctor)
                    .ThenInclude(d => d.User)
                .Include(m => m.Appointment)
                .AsSplitQuery()
                .FirstOrDefaultAsync(m => m.Id == id);
        }

        public async Task<IEnumerable<MedicalRecord>> GetMedicalRecordsByDateRangeAsync(Guid patientId, DateTime startDate, DateTime endDate)
        {
            return await _context.MedicalRecords
                .Include(m => m.Patient)
                    .ThenInclude(p => p.User)
                .Include(m => m.Doctor)
                    .ThenInclude(d => d.User)
                .AsSplitQuery()
                .Where(m => m.PatientId == patientId &&
                           m.RecordDate >= startDate &&
                           m.RecordDate <= endDate)
                .OrderByDescending(m => m.RecordDate)
                .ToListAsync();
        }
    }
}
