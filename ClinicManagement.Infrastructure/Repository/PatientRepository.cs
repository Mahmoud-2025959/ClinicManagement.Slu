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
    public class PatientRepository : GenericRepository<Patient>, IPatientRepository
    {
        public PatientRepository(AppDbContext context, ILogger<GenericRepository<Patient>> logger) : base(context, logger)
        {
        }

        public async Task<Patient> GetByUserIdAsync(Guid userid)
        {
            return await _context.Patients
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.User.Id == userid);
        }

        public async Task<IEnumerable<Patient>> GetPatientsWithUserInfoAsync()
        {

            return await _context.Patients
                .Include(p => p.User) // تأكد من تحميل بيانات المستخدم
                .OrderBy(p => p.LastName)
                .ThenBy(p => p.FirstName)
                .ToListAsync();
        }

        public async Task<Patient> GetPatientWithDetailsAsync(Guid id)
        {
            return await _context.Patients
                .Include(p => p.User)
                .Include(p => p.Appointments)
                    .ThenInclude(a => a.Doctor)
                    .ThenInclude(d => d.User)
                .Include(p => p.MedicalRecords)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<IEnumerable<Patient>> SearchPatientsAsync(string searchTerm)
        {
            return await _context.Patients
                .Include(p => p.User)
                .Where(p =>
                    p.User.firstname.Contains(searchTerm) ||
                    p.User.lastname.Contains(searchTerm) ||
                    p.User.Email.Contains(searchTerm) ||
                    p.User.PhoneNumber.Contains(searchTerm))
                .ToListAsync();
        }
    }
}
