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
    public class DoctorRepository : GenericRepository<Doctor>, IDoctorRepository
    {
        public DoctorRepository(AppDbContext context, ILogger<GenericRepository<Doctor>> logger) : base(context, logger)
        {
        }

        public async Task<Doctor> GetByUserIdAsync(Guid userId)
        {
            return await _context.Doctors
                .Include(d => d.User)
                .Include(d => d.Specializations)
                    .ThenInclude(ds => ds.Specialization)
                .FirstOrDefaultAsync(d => d.UserId == userId);
        }

        public async Task<IEnumerable<Doctor>> GetDoctorsWithUserInfoAsync()
        {
            return await _context.Doctors
                .Include(d => d.User)
                .Include(d => d.Specializations)
                    .ThenInclude(ds => ds.Specialization)
                .ToListAsync();
        }

        public async Task<Doctor> GetDoctorWithDetailsAsync(Guid id)
        {
            return await _context.Doctors
                .Include(d => d.User)
                .Include(d => d.Specializations)
                    .ThenInclude(ds => ds.Specialization)
                .Include(d => d.Appointments)
                    .ThenInclude(a => a.Patient)
                    .ThenInclude(p => p.User)
                .FirstOrDefaultAsync(d => d.Id == id);
        }

        public async Task<Doctor> GetDoctorWithSchedulesAsync(Guid id)
        {
            return await _context.Doctors
                .Include(d => d.User)
                .Include(d => d.Schedules)
                .FirstOrDefaultAsync(d => d.Id == id);
        }

        public async Task<IEnumerable<Doctor>> GetDoctorsBySpecialtyAsync(string specialty)
        {
            return await _context.Doctors
                .Include(d => d.User)
                .Include(d => d.Specializations)
                    .ThenInclude(ds => ds.Specialization)
                .Where(d => d.Specialty.Contains(specialty) ||
                           d.Specializations.Any(ds => ds.Specialization.Name.Contains(specialty)))
                .ToListAsync();
        }

        public async Task<IEnumerable<Doctor>> GetAvailableDoctorsAsync(DateTime date, TimeSpan time)
        {
            var dayOfWeek = date.DayOfWeek.ToString();

            return await _context.Doctors
                .Include(d => d.User)
                .Where(d => d.IsAvailable &&
                           d.WorkingDays.Contains(dayOfWeek) &&
                           d.StartTime <= time &&
                           d.EndTime >= time &&
                           !d.Appointments.Any(a =>
                               a.AppointmentDate.Date == date.Date &&
                               a.StartTime == time &&
                               a.Status != "Cancelled"))
                .ToListAsync();
        }

        //public async Task<IEnumerable<Doctor>> GetDoctorsBySpecialtyAsync(int experience)
        //{
        //    return await _context.Doctors
        //       .FirstOrDefaultAsync(a => a.YearsOfExperience == experience).ToListAsync();
        //}
    }
}
