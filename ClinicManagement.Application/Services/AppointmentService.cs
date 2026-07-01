using AutoMapper;
using ClinicManagement.Application.Contracts;
using ClinicManagement.Application.DTOs;
using ClinicManagement.Domain.Constants;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Enums;
using ClinicManagement.Domain.IRepository;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace ClinicManagement.Application.Services
{
    public class AppointmentService : IAppointmentService
    {
        private readonly IAppointmentRepository _appointmentRepository;
        private readonly IDoctorRepository _doctorRepository;
        private readonly IPatientRepository _patientRepository;
        private readonly IMapper _mapper;
        private readonly ILogger<AppointmentService> _logger;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AppointmentService(
            IAppointmentRepository appointmentRepository,
            IDoctorRepository doctorRepository,
            IPatientRepository patientRepository,
            IMapper mapper,
            ILogger<AppointmentService> logger,
            UserManager<ApplicationUser> userManager,
            IHttpContextAccessor httpContextAccessor)
        {
            _appointmentRepository = appointmentRepository;
            _doctorRepository = doctorRepository;
            _patientRepository = patientRepository;
            _mapper = mapper;
            _logger = logger;
            _userManager = userManager;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<AppointmentDto> CreateAppointmentAsync(CreateAppointmentDto createAppointmentDto, ClaimsPrincipal user)
        {
            try
            {
                _logger.LogInformation("Creating appointment - requested by user {User}", user.Identity?.Name);

                var currentUser = await _userManager.GetUserAsync(user);
                if (currentUser == null)
                    throw new UnauthorizedAccessException(ExceptionMessages.NotAuthenticatedShort);

                var currentUserRoles = await _userManager.GetRolesAsync(currentUser);
                var currentUserRole = currentUserRoles.FirstOrDefault() ?? Roles.Patient;

                if (currentUserRole == Roles.Patient)
                {
                    var patient = await _patientRepository.GetByUserIdAsync(currentUser.Id);
                    if (patient == null)
                    {
                        _logger.LogWarning("Patient profile not found for user ID: {UserId}", currentUser.Id);
                        throw new KeyNotFoundException(ExceptionMessages.PatientProfileRequired);
                    }

                    if (createAppointmentDto.PatientId != patient.Id)
                    {
                        _logger.LogWarning("Patient {PatientId} attempted to book appointment for another patient {TargetPatientId}",
                            patient.Id, createAppointmentDto.PatientId);
                        throw new UnauthorizedAccessException(ExceptionMessages.BookOwnAppointment);
                    }
                }
                else if (currentUserRole != Roles.Admin && currentUserRole != Roles.Secretary)
                {
                    throw new UnauthorizedAccessException(ExceptionMessages.NoAppointmentPermission);
                }

                var doctor = await _doctorRepository.GetByIdAsync(createAppointmentDto.DoctorId);
                if (doctor == null)
                {
                    _logger.LogWarning("Doctor with ID {DoctorId} not found", createAppointmentDto.DoctorId);
                    throw new KeyNotFoundException($"Doctor with ID {createAppointmentDto.DoctorId} not found.");
                }

                var patientForAppointment = await _patientRepository.GetByIdAsync(createAppointmentDto.PatientId);
                if (patientForAppointment == null)
                {
                    _logger.LogWarning("Patient with ID {PatientId} not found", createAppointmentDto.PatientId);
                    throw new KeyNotFoundException($"Patient with ID {createAppointmentDto.PatientId} not found.");
                }

                var isTimeSlotAvailable = await _appointmentRepository.IsTimeSlotAvailableAsync(
                    createAppointmentDto.DoctorId,
                    createAppointmentDto.AppointmentDate,
                    createAppointmentDto.StartTime,
                    createAppointmentDto.EndTime);

                if (!isTimeSlotAvailable)
                {
                    _logger.LogWarning("Time slot not available for doctor {DoctorId} on {Date} at {StartTime}",
                        createAppointmentDto.DoctorId, createAppointmentDto.AppointmentDate, createAppointmentDto.StartTime);
                    throw new InvalidOperationException(ExceptionMessages.SlotNotAvailable);
                }

                if (createAppointmentDto.AppointmentDate.Date < DateTime.Today)
                {
                    throw new ArgumentException(ExceptionMessages.DateNotInPast);
                }

                if (createAppointmentDto.StartTime >= createAppointmentDto.EndTime)
                {
                    throw new ArgumentException(ExceptionMessages.EndAfterStart);
                }

                var appointmentNumber = GenerateAppointmentNumber();

                var appointment = new Appointment
                {
                    Id = Guid.NewGuid(),
                    AppointmentNumber = appointmentNumber,
                    PatientId = createAppointmentDto.PatientId,
                    DoctorId = createAppointmentDto.DoctorId,
                    AppointmentDate = createAppointmentDto.AppointmentDate,
                    StartTime = createAppointmentDto.StartTime,
                    EndTime = createAppointmentDto.EndTime,
                    AppointmentType = createAppointmentDto.AppointmentType ?? Domain.Enums.AppointmentType.GeneralCheckup,
                    Description = createAppointmentDto.Description,
                    Reason = createAppointmentDto.Reason,
                    Notes = createAppointmentDto.Notes,
                    Status = AppointmentStatus.Scheduled,
                    IsCancelled = false,
                    IsCompleted = false,
                    Fee = doctor.ConsultationFee,
                    PaymentStatus = "Pending",
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = currentUser.Email
                };

                await _appointmentRepository.AddAsync(appointment);
                await _appointmentRepository.SaveChangesAsync();

                _logger.LogInformation("Appointment created successfully. ID: {AppointmentId}, Number: {AppointmentNumber}",
                    appointment.Id, appointment.AppointmentNumber);

                var createdAppointment = await _appointmentRepository.GetAppointmentWithDetailsAsync(appointment.Id);
                return _mapper.Map<AppointmentDto>(createdAppointment);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized access attempt to create appointment");
                throw;
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Resource not found while creating appointment");
                throw;
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Invalid operation while creating appointment");
                throw;
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid argument while creating appointment");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating appointment for Patient {PatientId} with Doctor {DoctorId}",
                    createAppointmentDto.PatientId, createAppointmentDto.DoctorId);
                throw new ApplicationException(ExceptionMessages.ErrorCreatingAppointment);
            }
        }

        public async Task<AppointmentDto> UpdateAppointmentAsync(Guid id, UpdateAppointmentDto updateAppointmentDto, ClaimsPrincipal user)
        {
            try
            {
                _logger.LogInformation("Updating appointment with ID: {AppointmentId}", id);

                var existingAppointment = await _appointmentRepository.GetByIdAsync(id);
                if (existingAppointment == null)
                {
                    throw new KeyNotFoundException($"Appointment with ID {id} not found.");
                }

                var currentUser = await _userManager.GetUserAsync(user);
                if (currentUser == null)
                    throw new UnauthorizedAccessException(ExceptionMessages.NotAuthenticatedShort);

                var currentUserRoles = await _userManager.GetRolesAsync(currentUser);
                if (!currentUserRoles.Any(r => r == Roles.Admin || r == Roles.Secretary))
                {
                    throw new UnauthorizedAccessException(ExceptionMessages.NoUpdatePermission);
                }

                var doctor = await _doctorRepository.GetByIdAsync(updateAppointmentDto.DoctorId);
                if (doctor == null)
                {
                    throw new KeyNotFoundException($"Doctor with ID {updateAppointmentDto.DoctorId} not found.");
                }

                var isTimeSlotAvailable = await _appointmentRepository.IsTimeSlotAvailableAsync(
                    updateAppointmentDto.DoctorId,
                    updateAppointmentDto.AppointmentDate,
                    updateAppointmentDto.StartTime,
                    updateAppointmentDto.EndTime,
                    id); 

                if (!isTimeSlotAvailable)
                {
                    throw new InvalidOperationException(ExceptionMessages.SelectedSlotNotAvailable);
                }

                if (updateAppointmentDto.StartTime >= updateAppointmentDto.EndTime)
                {
                    throw new ArgumentException(ExceptionMessages.EndAfterStart);
                }

                existingAppointment.DoctorId = updateAppointmentDto.DoctorId;
                existingAppointment.AppointmentDate = updateAppointmentDto.AppointmentDate;
                existingAppointment.StartTime = updateAppointmentDto.StartTime;
                existingAppointment.EndTime = updateAppointmentDto.EndTime;
                existingAppointment.AppointmentType = updateAppointmentDto.AppointmentType ?? existingAppointment.AppointmentType;
                existingAppointment.Description = updateAppointmentDto.Description ?? existingAppointment.Description;
                existingAppointment.LastModifiedDate = DateTime.UtcNow;

                _appointmentRepository.Update(existingAppointment);
                await _appointmentRepository.SaveChangesAsync();

                _logger.LogInformation("Appointment with ID: {AppointmentId} updated successfully", id);

                return _mapper.Map<AppointmentDto>(existingAppointment);
            }
            catch (Exception ex) when (ex is KeyNotFoundException || ex is UnauthorizedAccessException ||
                                     ex is InvalidOperationException || ex is ArgumentException)
            {
                _logger.LogWarning(ex, "Validation error while updating appointment {AppointmentId}", id);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating appointment with ID: {AppointmentId}", id);
                throw new ApplicationException(ExceptionMessages.ErrorUpdatingAppointment);
            }
        }

        public async Task<AppointmentDto> GetAppointmentByIdAsync(Guid id, ClaimsPrincipal user)
        {
            try
            {
                _logger.LogInformation("Getting appointment by ID: {AppointmentId}", id);

                var appointment = await _appointmentRepository.GetAppointmentWithDetailsAsync(id);
                if (appointment == null)
                {
                    throw new KeyNotFoundException($"Appointment with ID {id} not found.");
                }

                await CheckAppointmentAccessPermissionAsync(appointment, user);

                _logger.LogInformation("Successfully retrieved appointment with ID: {AppointmentId}", id);
                return _mapper.Map<AppointmentDto>(appointment);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Appointment {AppointmentId} not found", id);
                throw;
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized access to appointment {AppointmentId}", id);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting appointment by ID: {AppointmentId}", id);
                throw new ApplicationException(ExceptionMessages.ErrorRetrievingAppointment);
            }
        }

        public async Task<IEnumerable<AppointmentDto>> GetAllAppointmentsAsync(ClaimsPrincipal user)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(user);
                if (currentUser == null)
                    throw new UnauthorizedAccessException(ExceptionMessages.NotAuthenticatedShort);

                var currentUserRoles = await _userManager.GetRolesAsync(currentUser);

                if (!currentUserRoles.Any(r => r == Roles.Admin || r == Roles.Secretary || r == Roles.Doctor))
                {
                    throw new UnauthorizedAccessException(ExceptionMessages.NoViewAllPermission);
                }

                var appointments = await _appointmentRepository.GetAllAsync();
                return _mapper.Map<IEnumerable<AppointmentDto>>(appointments);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized attempt to access all appointments");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all appointments");
                throw new ApplicationException(ExceptionMessages.ErrorRetrievingAppointments);
            }
        }

        public async Task<IEnumerable<AppointmentDto>> GetCurrentUserAppointmentsAsync(ClaimsPrincipal user)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(user);
                if (currentUser == null)
                    throw new UnauthorizedAccessException(ExceptionMessages.NotAuthenticatedShort);

                var currentUserRoles = await _userManager.GetRolesAsync(currentUser);
                var primaryRole = currentUserRoles.FirstOrDefault() ?? Roles.Patient;

                IEnumerable<Appointment> appointments;

                if (primaryRole == Roles.Patient)
                {
                    var patient = await _patientRepository.GetByUserIdAsync(currentUser.Id);
                    if (patient == null)
                        throw new KeyNotFoundException(ExceptionMessages.PatientProfileNotFound);

                    appointments = await _appointmentRepository.GetAppointmentsByPatientAsync(patient.Id);
                }
                else if (primaryRole == Roles.Doctor)
                {
                    var doctor = await _doctorRepository.GetByUserIdAsync(currentUser.Id);
                    if (doctor == null)
                        throw new KeyNotFoundException(ExceptionMessages.DoctorProfileNotFound);

                    appointments = await _appointmentRepository.GetAppointmentsByDoctorAsync(doctor.Id);
                }
                else
                {
                    appointments = await _appointmentRepository.GetAllAppointmentsWithDetailsAsync();
                }

                return _mapper.Map<IEnumerable<AppointmentDto>>(appointments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting current user appointments");
                throw new ApplicationException(ExceptionMessages.ErrorRetrievingMyAppointments);
            }
        }

        public async Task<IEnumerable<AppointmentDto>> GetTodayAppointmentsAsync(ClaimsPrincipal user)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(user);
                if (currentUser == null)
                    throw new UnauthorizedAccessException(ExceptionMessages.NotAuthenticatedShort);

                var currentUserRoles = await _userManager.GetRolesAsync(currentUser);

                if (!currentUserRoles.Any(r => r == Roles.Admin || r == Roles.Secretary || r == Roles.Doctor))
                {
                    throw new UnauthorizedAccessException(ExceptionMessages.NoViewTodayPermission);
                }

                var appointments = await _appointmentRepository.GetTodayAppointmentsAsync();
                return _mapper.Map<IEnumerable<AppointmentDto>>(appointments);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized attempt to access today's appointments");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting today's appointments");
                throw new ApplicationException(ExceptionMessages.ErrorRetrievingTodayAppointments);
            }
        }

        public async Task CancelAppointmentAsync(Guid id, ClaimsPrincipal user, string cancellationReason = "")
        {
            try
            {
                _logger.LogInformation("Cancelling appointment with ID: {AppointmentId}", id);

                var appointment = await _appointmentRepository.GetByIdAsync(id);
                if (appointment == null)
                    throw new KeyNotFoundException($"Appointment with ID {id} not found.");

                await CheckCancelPermissionAsync(appointment, user);

                if (appointment.AppointmentDate.Date < DateTime.Today.Date)
                    throw new InvalidOperationException(ExceptionMessages.CantCancelPast);

                if (appointment.IsCancelled)
                    throw new InvalidOperationException(ExceptionMessages.AlreadyCancelled);

                if (appointment.IsCompleted)
                    throw new InvalidOperationException(ExceptionMessages.CantCancelCompleted);

                appointment.Cancel(cancellationReason ?? "Cancelled by user");
                appointment.LastModifiedDate = DateTime.UtcNow;

                _appointmentRepository.Update(appointment);
                await _appointmentRepository.SaveChangesAsync();

                _logger.LogInformation("Appointment {AppointmentId} cancelled successfully", id);
            }
            catch (Exception ex) when (ex is KeyNotFoundException || ex is UnauthorizedAccessException || ex is InvalidOperationException)
            {
                _logger.LogWarning(ex, "Cannot cancel appointment {AppointmentId}", id);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cancelling appointment {AppointmentId}", id);
                throw new ApplicationException(ExceptionMessages.ErrorCancellingAppointment);
            }
        }

        public async Task CompleteAppointmentAsync(Guid id, ClaimsPrincipal user)
        {
            try
            {
                _logger.LogInformation("Completing appointment with ID: {AppointmentId}", id);

                var appointment = await _appointmentRepository.GetByIdAsync(id);
                if (appointment == null)
                    throw new KeyNotFoundException($"Appointment with ID {id} not found.");

                var currentUser = await _userManager.GetUserAsync(user);
                if (currentUser == null)
                    throw new UnauthorizedAccessException(ExceptionMessages.NotAuthenticatedShort);

                var currentUserRoles = await _userManager.GetRolesAsync(currentUser);
                var isAdmin = currentUserRoles.Contains(Roles.Admin);
                var isDoctor = currentUserRoles.Contains(Roles.Doctor);

                if (!isAdmin && !isDoctor)
                    throw new UnauthorizedAccessException(ExceptionMessages.NoCompletePermission);

                if (isDoctor)
                {
                    var doctor = await _doctorRepository.GetByUserIdAsync(currentUser.Id);
                    if (doctor == null || appointment.DoctorId != doctor.Id)
                        throw new UnauthorizedAccessException(ExceptionMessages.CompleteOwnOnly);
                }

                if (appointment.IsCompleted)
                    throw new InvalidOperationException(ExceptionMessages.AlreadyCompleted);

                if (appointment.IsCancelled)
                    throw new InvalidOperationException(ExceptionMessages.CantCompleteCancelled);

                appointment.Complete();
                appointment.PaymentStatus = "Paid";
                appointment.LastModifiedDate = DateTime.UtcNow;

                _appointmentRepository.Update(appointment);
                await _appointmentRepository.SaveChangesAsync();

                _logger.LogInformation("Appointment {AppointmentId} completed successfully", id);
            }
            catch (Exception ex) when (ex is KeyNotFoundException || ex is UnauthorizedAccessException || ex is InvalidOperationException)
            {
                _logger.LogWarning(ex, "Cannot complete appointment {AppointmentId}", id);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error completing appointment {AppointmentId}", id);
                throw new ApplicationException(ExceptionMessages.ErrorCompletingAppointment);
            }
        }

        public async Task<AppointmentDto> RescheduleAppointmentAsync(Guid id, RescheduleAppointmentDto rescheduleDto, ClaimsPrincipal user)
        {
            try
            {
                _logger.LogInformation("Rescheduling appointment {AppointmentId}", id);

                var appointment = await _appointmentRepository.GetAppointmentWithDetailsAsync(id);
                if (appointment == null)
                    throw new KeyNotFoundException($"Appointment with ID {id} not found.");

                await CheckAppointmentAccessPermissionAsync(appointment, user);

                if (!await IsTimeSlotAvailableAsync(appointment.DoctorId,
                    rescheduleDto.NewAppointmentDate, rescheduleDto.NewStartTime, rescheduleDto.NewEndTime, id))
                {
                    throw new InvalidOperationException(ExceptionMessages.SlotNotAvailableDifferent);
                }

                var appointmentResult = await _appointmentRepository.RescheduleAppointmentAsync(
                    id, rescheduleDto.NewAppointmentDate, rescheduleDto.NewStartTime, rescheduleDto.NewEndTime, rescheduleDto.RescheduleReason ?? "");

                _logger.LogInformation("Appointment {AppointmentId} rescheduled successfully", id);
                return _mapper.Map<AppointmentDto>(appointmentResult);
            }
            catch (Exception ex) when (ex is KeyNotFoundException || ex is UnauthorizedAccessException || ex is InvalidOperationException)
            {
                _logger.LogWarning(ex, "Cannot reschedule appointment {AppointmentId}", id);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error rescheduling appointment {AppointmentId}", id);
                throw new ApplicationException(ExceptionMessages.ErrorReschedulingAppointment);
            }
        }

        public async Task<bool> IsTimeSlotAvailableAsync(Guid doctorId, DateTime date, TimeSpan startTime, TimeSpan endTime, Guid? excludeAppointmentId = null)
        {
            try
            {
                return await _appointmentRepository.IsTimeSlotAvailableAsync(
                    doctorId, date, startTime, endTime, excludeAppointmentId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking time slot availability");
                throw new ApplicationException(ExceptionMessages.ErrorCheckingSlot);
            }
        }

        private async Task CheckAppointmentAccessPermissionAsync(Appointment appointment, ClaimsPrincipal user)
        {
            var currentUser = await _userManager.GetUserAsync(user);
            if (currentUser == null)
                throw new UnauthorizedAccessException(ExceptionMessages.NotAuthenticatedShort);

            var currentUserRoles = await _userManager.GetRolesAsync(currentUser);

            if (currentUserRoles.Any(r => r == Roles.Admin || r == Roles.Secretary))
                return;

            if (currentUserRoles.Contains(Roles.Doctor))
            {
                var doctor = await _doctorRepository.GetByUserIdAsync(currentUser.Id);
                if (doctor != null && appointment.DoctorId == doctor.Id)
                    return;
            }

            if (currentUserRoles.Contains(Roles.Patient))
            {
                var patient = await _patientRepository.GetByUserIdAsync(currentUser.Id);
                if (patient != null && appointment.PatientId == patient.Id)
                    return;
            }

            throw new UnauthorizedAccessException(ExceptionMessages.NoViewAppointment);
        }

        private async Task CheckCancelPermissionAsync(Appointment appointment, ClaimsPrincipal user)
        {
            var currentUser = await _userManager.GetUserAsync(user);
            if (currentUser == null)
                throw new UnauthorizedAccessException(ExceptionMessages.NotAuthenticatedShort);

            var currentUserRoles = await _userManager.GetRolesAsync(currentUser);

            if (currentUserRoles.Any(r => r == Roles.Admin || r == Roles.Secretary))
                return;

            if (currentUserRoles.Contains(Roles.Doctor))
            {
                var doctor = await _doctorRepository.GetByUserIdAsync(currentUser.Id);
                if (doctor != null && appointment.DoctorId == doctor.Id)
                    return;
            }

            if (currentUserRoles.Contains(Roles.Patient))
            {
                var patient = await _patientRepository.GetByUserIdAsync(currentUser.Id);
                if (patient != null && appointment.PatientId == patient.Id)
                    return;
            }

            throw new UnauthorizedAccessException(ExceptionMessages.NoCancelPermission);
        }

        private string GenerateAppointmentNumber()
        {
            var datePart = DateTime.Now.ToString("yyyyMMdd");
            var randomPart = Guid.NewGuid().ToString().Substring(0, 6).ToUpper();
            return $"APT-{datePart}-{randomPart}";
        }

        public async Task<IEnumerable<AppointmentDto>> GetUpcomingAppointmentsAsync(ClaimsPrincipal user)
        {
            try
            {
                var appointments = await _appointmentRepository.GetUpcomingAppointmentsAsync();
                return _mapper.Map<IEnumerable<AppointmentDto>>(appointments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting upcoming appointments");
                throw new ApplicationException(ExceptionMessages.ErrorRetrievingUpcoming);
            }
        }

        public async Task<AppointmentStatisticsDto> GetAppointmentStatisticsAsync(ClaimsPrincipal user)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(user);
                if (currentUser == null)
                    throw new UnauthorizedAccessException(ExceptionMessages.NotAuthenticatedShort);

                var currentUserRoles = await _userManager.GetRolesAsync(currentUser);
                if (!currentUserRoles.Any(r => r == Roles.Admin || r == Roles.Secretary || r == Roles.Doctor))
                {
                    throw new UnauthorizedAccessException(ExceptionMessages.NoViewStatistics);
                }

                var statistics = await _appointmentRepository.GetAppointmentStatisticsAsync();
                return _mapper.Map<AppointmentStatisticsDto>(statistics);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting appointment statistics");
                throw new ApplicationException(ExceptionMessages.ErrorRetrievingStatistics);
            }
        }
        public async Task<IEnumerable<AppointmentDto>> GetFilteredAppointmentsAsync(AppointmentFilterDto filter, ClaimsPrincipal user)
        {
            try
            {
                _logger.LogInformation("Getting filtered appointments");

                var currentUser = await _userManager.GetUserAsync(user);
                if (currentUser == null)
                    throw new UnauthorizedAccessException(ExceptionMessages.NotAuthenticatedShort);

                var currentUserRoles = await _userManager.GetRolesAsync(currentUser);

                if (!currentUserRoles.Any(r => r == Roles.Admin || r == Roles.Secretary || r == Roles.Doctor))
                {
                    throw new UnauthorizedAccessException(ExceptionMessages.NoFilterPermission);
                }

                if (currentUserRoles.Contains(Roles.Doctor))
                {
                    var doctor = await _doctorRepository.GetByUserIdAsync(currentUser.Id);
                    if (doctor != null)
                    {
                        filter.DoctorId = doctor.Id; 
                    }
                }
                AppointmentFilterDto mapping = new AppointmentFilterDto
                {
                    StartDate = filter.StartDate,
                    EndDate = filter.EndDate,
                    DoctorId = filter.DoctorId,
                    PatientId = filter.PatientId,
                    Status = filter.Status,
                    AppointmentType = filter.AppointmentType,
                    
                };
                var appointments = await _appointmentRepository.GetFilteredAppointmentsAsync(mapping);

                return _mapper.Map<IEnumerable<AppointmentDto>>(appointments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting filtered appointments");
                throw new ApplicationException(ExceptionMessages.ErrorRetrievingFilteredAppts);
            }
        }

        public async Task<bool> CheckAvailabilityAsync(Guid doctorId, DateTime date, TimeSpan startTime, TimeSpan endTime)
        {
            try
            {
                _logger.LogInformation("Checking availability for doctor {DoctorId} on {Date} from {StartTime} to {EndTime}",
                    doctorId, date, startTime, endTime);

                var doctor = await _doctorRepository.GetByIdAsync(doctorId);
                if (doctor == null)
                {
                    _logger.LogWarning("Doctor with ID {DoctorId} not found", doctorId);
                    throw new KeyNotFoundException($"Doctor with ID {doctorId} not found.");
                }

                if (date.Date < DateTime.Today)
                {
                    return false;
                }

                if (startTime < new TimeSpan(9, 0, 0) || endTime > new TimeSpan(17, 0, 0))
                {
                    _logger.LogWarning("Time slot {StartTime}-{EndTime} is outside working hours", startTime, endTime);
                    return false;
                }

                if ((endTime - startTime).TotalMinutes < 30)
                {
                    _logger.LogWarning("Time slot {StartTime}-{EndTime} is less than 30 minutes", startTime, endTime);
                    return false;
                }

                return await IsTimeSlotAvailableAsync(doctorId, date, startTime, endTime);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking availability for doctor {DoctorId}", doctorId);
                throw new ApplicationException(ExceptionMessages.ErrorCheckingAvailability);
            }
        }

        public async Task<IEnumerable<AppointmentSlotDto>> GetAvailableSlotsAsync(Guid doctorId, DateTime date, ClaimsPrincipal user)
        {
            try
            {
                _logger.LogInformation("Getting available slots for doctor {DoctorId} on {Date}", doctorId, date);

                var currentUser = await _userManager.GetUserAsync(user);
                if (currentUser == null)
                    throw new UnauthorizedAccessException(ExceptionMessages.NotAuthenticatedShort);

                var currentUserRoles = await _userManager.GetRolesAsync(currentUser);
                if (!currentUserRoles.Any(r => r == Roles.Admin || r == Roles.Secretary || r == Roles.Patient || r == Roles.Doctor))
                {
                    throw new UnauthorizedAccessException(ExceptionMessages.NoViewSlotsPermission);
                }

                var doctor = await _doctorRepository.GetDoctorWithSchedulesAsync(doctorId);
                if (doctor == null)
                {
                    throw new KeyNotFoundException($"Doctor with ID {doctorId} not found.");
                }

                if (date.Date < DateTime.Today)
                {
                    return Enumerable.Empty<AppointmentSlotDto>();
                }

                var schedule = doctor.Schedules.FirstOrDefault(s => s.DayOfWeek == date.DayOfWeek && s.IsWorking);
                if (schedule == null)
                {
                    _logger.LogInformation("Doctor {DoctorId} has no working schedule for {DayOfWeek}", doctorId, date.DayOfWeek);
                    return Enumerable.Empty<AppointmentSlotDto>();
                }

                var existingAppointments = await _appointmentRepository.GetAppointmentsByDoctorAndDateAsync(doctorId, date);

                var slots = new List<AppointmentSlotDto>();
                var startTime = schedule.StartTime;
                var endTime = schedule.EndTime;
                var slotDuration = TimeSpan.FromMinutes(schedule.SlotDuration > 0 ? schedule.SlotDuration : 30);

                for (var time = startTime; time + slotDuration <= endTime; time = time.Add(slotDuration))
                {
                    var slotEnd = time.Add(slotDuration);

                    var bookedAppointment = existingAppointments.FirstOrDefault(a =>
                        (time >= a.StartTime && time < a.EndTime) ||
                        (slotEnd > a.StartTime && slotEnd <= a.EndTime) ||
                        (time <= a.StartTime && slotEnd >= a.EndTime));

                    slots.Add(new AppointmentSlotDto
                    {
                        DoctorId = doctorId,
                        DoctorName = doctor.User != null ? $"Dr. {doctor.User.firstname} {doctor.User.lastname}" : doctor.Name,
                        Date = date,
                        StartTime = time,
                        EndTime = slotEnd,
                        IsAvailable = bookedAppointment == null,
                        BookedAppointmentId = bookedAppointment?.Id,
                        BookedPatientName = bookedAppointment?.Patient?.User != null
                            ? $"{bookedAppointment.Patient.User.firstname} {bookedAppointment.Patient.User.lastname}"
                            : null
                    });
                }

                _logger.LogInformation("Generated {Count} time slots for doctor {DoctorId} on {Date}", slots.Count, doctorId, date);
                return slots;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting available slots for doctor {DoctorId}", doctorId);
                throw new ApplicationException(ExceptionMessages.ErrorRetrievingAvailableSlots);
            }
        }

    }
}