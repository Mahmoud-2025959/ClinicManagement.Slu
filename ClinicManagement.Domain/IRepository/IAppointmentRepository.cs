using ClinicManagement.Application.DTOs;
using ClinicManagement.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Domain.IRepository
{
    public interface IAppointmentRepository : IGenericRepository<Appointment>
    {
        Task<IEnumerable<Appointment>> GetAppointmentsByPatientAsync(Guid patientId);
        Task<IEnumerable<Appointment>> GetAppointmentsByDoctorAsync(Guid doctorId);
        Task<IEnumerable<Appointment>> GetAppointmentsByDateAsync(DateTime date);
        Task<IEnumerable<Appointment>> GetAppointmentsByDateRangeAsync(DateTime startDate, DateTime endDate);
        Task<IEnumerable<Appointment>> GetUpcomingAppointmentsAsync();
        Task<IEnumerable<Appointment>> GetTodayAppointmentsAsync();
        Task<bool> IsTimeSlotAvailableAsync(Guid doctorId, DateTime date, TimeSpan startTime);
        Task<Appointment> GetAppointmentWithDetailsAsync(Guid id);
        Task<IEnumerable<Appointment>> GetAllAppointmentsWithDetailsAsync();
        Task<IEnumerable<Appointment>> GetAppointmentsByStatusAsync(string status);
        Task<int> GetAppointmentCountByStatusAsync(string status);

        Task<IEnumerable<Appointment>> GetFilteredAppointmentsAsync(AppointmentFilteerDto filter);

        // Availability checks
        Task<bool> IsTimeSlotAvailableAsync(Guid doctorId, DateTime date, TimeSpan startTime, TimeSpan endTime, Guid? excludeAppointmentId = null);

        // Management operations

        // Statistics
        Task<AppointmentStatisticsDto> GetAppointmentStatisticsAsync();
        Task<Appointment> RescheduleAppointmentAsync(Guid appointmentId, DateTime newDate, TimeSpan newStartTime, TimeSpan newEndTime, string rescheduleReason);
    }

}
public class AppointmentStatisticsDto
{
    public int TotalAppointments { get; set; }
    public int TodayAppointments { get; set; }
    public int UpcomingAppointments { get; set; }
    public int CompletedAppointments { get; set; }
    public int CancelledAppointments { get; set; }
    public int PendingAppointments { get; set; }
    public decimal TotalRevenue { get; set; }
    public Dictionary<string, int> AppointmentsByType { get; set; } = new();
    public Dictionary<string, int> AppointmentsByStatus { get; set; } = new();
    public object NewPatientsThisMonth { get; set; }
}
