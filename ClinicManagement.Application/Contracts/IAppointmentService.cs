using ClinicManagement.Application.DTOs;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;

namespace ClinicManagement.Application.Contracts
{
    public interface IAppointmentService
    {
        // Basic CRUD operations
        Task<AppointmentDto> CreateAppointmentAsync(CreateAppointmentDto createAppointmentDto, ClaimsPrincipal user);
        Task<AppointmentDto> UpdateAppointmentAsync(Guid id, UpdateAppointmentDto updateAppointmentDto, ClaimsPrincipal user);
        Task<AppointmentDto> GetAppointmentByIdAsync(Guid id, ClaimsPrincipal user);
        Task<IEnumerable<AppointmentDto>> GetAllAppointmentsAsync(ClaimsPrincipal user);
        Task<IEnumerable<AppointmentDto>> GetCurrentUserAppointmentsAsync(ClaimsPrincipal user);
        Task<IEnumerable<AppointmentDto>> GetTodayAppointmentsAsync(ClaimsPrincipal user);

        // Appointment management
        Task CancelAppointmentAsync(Guid id, ClaimsPrincipal user, string cancellationReason = "");
        Task CompleteAppointmentAsync(Guid id, ClaimsPrincipal user);
        Task<AppointmentDto> RescheduleAppointmentAsync(Guid id, RescheduleAppointmentDto rescheduleDto, ClaimsPrincipal user);

        // New methods for filtering and availability
        Task<IEnumerable<AppointmentDto>> GetFilteredAppointmentsAsync(AppointmentFilterDto filter, ClaimsPrincipal user);
        Task<bool> CheckAvailabilityAsync(Guid doctorId, DateTime date, TimeSpan startTime, TimeSpan endTime);
        Task<IEnumerable<AppointmentSlotDto>> GetAvailableSlotsAsync(Guid doctorId, DateTime date, ClaimsPrincipal user);

        // Additional methods
        Task<IEnumerable<AppointmentDto>> GetUpcomingAppointmentsAsync(ClaimsPrincipal user);
        Task<AppointmentStatisticsDto> GetAppointmentStatisticsAsync(ClaimsPrincipal user);

        // Utility methods
        Task<bool> IsTimeSlotAvailableAsync(Guid doctorId, DateTime date, TimeSpan startTime, TimeSpan endTime, Guid? excludeAppointmentId = null);
    }
}