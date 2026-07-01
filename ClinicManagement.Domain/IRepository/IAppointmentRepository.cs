using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Enums;
using System.ComponentModel.DataAnnotations;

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

        Task<IEnumerable<Appointment>> GetFilteredAppointmentsAsync(AppointmentFilterDto filter);

        // Availability checks
        Task<bool> IsTimeSlotAvailableAsync(Guid doctorId, DateTime date, TimeSpan startTime, TimeSpan endTime, Guid? excludeAppointmentId = null);

        // Management operations
        Task<List<Appointment>> GetAppointmentsByDoctorAndDateAsync(Guid doctorId, DateTime date);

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

public class AppointmentFilterDto
{
    [Display(Name = "Start Date")]
    [DataType(DataType.Date)]
    public DateTime? StartDate { get; set; }

    [Display(Name = "End Date")]
    [DataType(DataType.Date)]
    public DateTime? EndDate { get; set; }

    [Display(Name = "Doctor")]
    public Guid? DoctorId { get; set; }

    [Display(Name = "Patient")]
    public Guid? PatientId { get; set; }

    [Display(Name = "Status")]
    public string? Status { get; set; }

    [Display(Name = "Appointment Type")]
    public AppointmentType? AppointmentType { get; set; }
}
