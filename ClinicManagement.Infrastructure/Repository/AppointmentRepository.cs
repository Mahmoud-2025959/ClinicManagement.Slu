using ClinicManagement.Application.DTOs;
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
    public class AppointmentRepository : GenericRepository<Appointment>, IAppointmentRepository
    {
        public AppointmentRepository(AppDbContext context, ILogger<GenericRepository<Appointment>> logger) : base(context, logger)
        {
        }
        public async Task<bool> IsTimeSlotAvailableAsync(Guid doctorId, DateTime date, TimeSpan startTime, TimeSpan endTime, Guid? excludeAppointmentId = null)
        {
            var query = _context.Appointments
                .Where(a => a.DoctorId == doctorId &&
                           a.AppointmentDate.Date == date.Date &&
                           !a.IsCancelled);

            if (excludeAppointmentId.HasValue)
            {
                query = query.Where(a => a.Id != excludeAppointmentId.Value);
            }

            var existingAppointments = await query.ToListAsync();

            return !existingAppointments.Any(a =>
                (startTime >= a.StartTime && startTime < a.EndTime) ||
                (endTime > a.StartTime && endTime <= a.EndTime) ||
                (startTime <= a.StartTime && endTime >= a.EndTime));
        }

        // ⬅️ method جديدة للـ Reschedule
        public async Task<Appointment> RescheduleAppointmentAsync(Guid appointmentId, DateTime newDate, TimeSpan newStartTime, TimeSpan newEndTime, string rescheduleReason)
        {
            var appointment = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .FirstOrDefaultAsync(a => a.Id == appointmentId);

            if (appointment == null)
                throw new KeyNotFoundException("Appointment not found");

            if (appointment.IsCancelled)
                throw new InvalidOperationException("Cannot reschedule a cancelled appointment");

            if (appointment.IsCompleted)
                throw new InvalidOperationException("Cannot reschedule a completed appointment");

            // حفظ البيانات القديمة للسجل
            var oldDate = appointment.AppointmentDate;
            var oldStartTime = appointment.StartTime;
            var oldEndTime = appointment.EndTime;

            // تحديث الموعد
            appointment.AppointmentDate = newDate;
            appointment.StartTime = newStartTime;
            appointment.EndTime = newEndTime;
            appointment.RescheduleReason = rescheduleReason;
            appointment.LastModifiedDate = DateTime.UtcNow;

            // إضافة سجل التعديل
            appointment.RescheduleHistory += $"[{DateTime.UtcNow:yyyy-MM-dd HH:mm}] " +
                                           $"Rescheduled from {oldDate:yyyy-MM-dd} {oldStartTime:hh\\:mm} to {newDate:yyyy-MM-dd} {newStartTime:hh\\:mm}. " +
                                           $"Reason: {rescheduleReason}\n";

            await _context.SaveChangesAsync();
            return appointment;
        }
    
        public async Task<IEnumerable<Appointment>> GetAppointmentsByPatientAsync(Guid patientId)
        {
            return await _context.Appointments
                .Include(a => a.Patient)
                    .ThenInclude(p => p.User)
                .Include(a => a.Doctor)
                    .ThenInclude(d => d.User)
                .Where(a => a.PatientId == patientId)
                .OrderByDescending(a => a.AppointmentDate)
                .ThenBy(a => a.StartTime)
                .ToListAsync();
        }

        public async Task<IEnumerable<Appointment>> GetAppointmentsByDoctorAsync(Guid doctorId)
        {
            return await _context.Appointments
                .Include(a => a.Patient)
                    .ThenInclude(p => p.User)
                .Include(a => a.Doctor)
                    .ThenInclude(d => d.User)
                .Where(a => a.DoctorId == doctorId)
                .OrderByDescending(a => a.AppointmentDate)
                .ThenBy(a => a.StartTime)
                .ToListAsync();
        }

        public async Task<IEnumerable<Appointment>> GetAppointmentsByDateAsync(DateTime date)
        {
            return await _context.Appointments
                .Include(a => a.Patient)
                    .ThenInclude(p => p.User)
                .Include(a => a.Doctor)
                    .ThenInclude(d => d.User)
                .Where(a => a.AppointmentDate.Date == date.Date)
                .OrderBy(a => a.StartTime)
                .ToListAsync();
        }

        public async Task<IEnumerable<Appointment>> GetAppointmentsByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            return await _context.Appointments
                .Include(a => a.Patient)
                    .ThenInclude(p => p.User)
                .Include(a => a.Doctor)
                    .ThenInclude(d => d.User)
                .Where(a => a.AppointmentDate.Date >= startDate.Date &&
                           a.AppointmentDate.Date <= endDate.Date)
                .OrderBy(a => a.AppointmentDate)
                .ThenBy(a => a.StartTime)
                .ToListAsync();
        }

        public async Task<IEnumerable<Appointment>> GetUpcomingAppointmentsAsync()
        {
            var today = DateTime.Today;
            return await _context.Appointments
                .Include(a => a.Patient)
                    .ThenInclude(p => p.User)
                .Include(a => a.Doctor)
                    .ThenInclude(d => d.User)
                .Where(a => a.AppointmentDate >= today &&
                           a.Status == "Scheduled")
                .OrderBy(a => a.AppointmentDate)
                .ThenBy(a => a.StartTime)
                .Take(50) // Limit to recent 50 appointments
                .ToListAsync();
        }

        public async Task<IEnumerable<Appointment>> GetTodayAppointmentsAsync()
        {
            var today = DateTime.Today;
            return await _context.Appointments
                .Include(a => a.Patient)
                    .ThenInclude(p => p.User)
                .Include(a => a.Doctor)
                    .ThenInclude(d => d.User)
                .Where(a => a.AppointmentDate.Date == today)
                .OrderBy(a => a.StartTime)
                .ToListAsync();
        }

        public async Task<bool> IsTimeSlotAvailableAsync(Guid doctorId, DateTime date, TimeSpan startTime)
        {
            return !await _context.Appointments
                .AnyAsync(a => a.DoctorId == doctorId &&
                              a.AppointmentDate.Date == date.Date &&
                              a.StartTime == startTime &&
                              (a.Status == "Scheduled" || a.Status == "Confirmed"));
        }

        public async Task<Appointment> GetAppointmentWithDetailsAsync(Guid id)
        {
            return await _context.Appointments
                .Include(a => a.Patient)
                    .ThenInclude(p => p.User)
                .Include(a => a.Doctor)
                    .ThenInclude(d => d.User)
                .Include(a => a.PaymentStatus)
                .FirstOrDefaultAsync(a => a.Id == id);
        }

        public async Task<IEnumerable<Appointment>> GetAppointmentsByStatusAsync(string status)
        {
            return await _context.Appointments
                .Include(a => a.Patient)
                    .ThenInclude(p => p.User)
                .Include(a => a.Doctor)
                    .ThenInclude(d => d.User)
                .Where(a => a.Status == status)
                .OrderByDescending(a => a.AppointmentDate)
                .ToListAsync();
        }

        public async Task<int> GetAppointmentCountByStatusAsync(string status)
        {
            return await _context.Appointments
                .CountAsync(a => a.Status == status);
        }

        public async Task<IEnumerable<Appointment>> GetFilteredAppointmentsAsync(AppointmentFilteerDto filter)
        {
            var query = _context.Appointments
                .Include(a => a.Patient)
                    .ThenInclude(p => p.User)
                .Include(a => a.Doctor)
                    .ThenInclude(d => d.User)
                .AsQueryable();

            // Apply filters
            if (filter.StartDate.HasValue)
            {
                query = query.Where(a => a.AppointmentDate >= filter.StartDate.Value);
            }

            if (filter.EndDate.HasValue)
            {
                query = query.Where(a => a.AppointmentDate <= filter.EndDate.Value);
            }

            if (filter.DoctorId.HasValue)
            {
                query = query.Where(a => a.DoctorId == filter.DoctorId.Value);
            }

            if (filter.PatientId.HasValue)
            {
                query = query.Where(a => a.PatientId == filter.PatientId.Value);
            }

            if (!string.IsNullOrEmpty(filter.Status))
            {
                query = query.Where(a => a.Status == filter.Status);
            }

            if (!string.IsNullOrEmpty(filter.AppointmentType))
            {
                query = query.Where(a => a.AppointmentType == filter.AppointmentType);
            }

            return await query
                .OrderByDescending(a => a.AppointmentDate)
                .ThenBy(a => a.StartTime)
                .ToListAsync();
        }
        public async Task<AppointmentStatisticsDto> GetAppointmentStatisticsAsync()
        {
            var today = DateTime.Today;
            var startOfMonth = new DateTime(today.Year, today.Month, 1);
            var endOfMonth = startOfMonth.AddMonths(1).AddDays(-1);

            var appointments = await _context.Appointments
                .Where(a => a.AppointmentDate >= startOfMonth && a.AppointmentDate <= endOfMonth)
                .ToListAsync();

            var statistics = new AppointmentStatisticsDto
            {
                TotalAppointments = await _context.Appointments.CountAsync(),
                TodayAppointments = await _context.Appointments
                    .CountAsync(a => a.AppointmentDate.Date == today),
                UpcomingAppointments = await _context.Appointments
                    .CountAsync(a => a.AppointmentDate.Date > today && !a.IsCancelled),
                CompletedAppointments = appointments.Count(a => a.IsCompleted),
                CancelledAppointments = appointments.Count(a => a.IsCancelled),
                PendingAppointments = appointments.Count(a => !a.IsCompleted && !a.IsCancelled),
                TotalRevenue = appointments.Where(a => a.PaymentStatus == "Paid").Sum(a => a.Fee)
            };

            // Appointments by type
            statistics.AppointmentsByType = appointments
                .GroupBy(a => a.AppointmentType)
                .ToDictionary(g => g.Key, g => g.Count());

            // Appointments by status
            statistics.AppointmentsByStatus = appointments
                .GroupBy(a => a.Status)
                .ToDictionary(g => g.Key, g => g.Count());

            return statistics;
        }
    }
}
