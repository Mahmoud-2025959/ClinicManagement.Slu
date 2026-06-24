using AutoMapper;
using ClinicManagement.Application.Contracts;
using ClinicManagement.Application.DTOs;
using ClinicManagement.Domain.Entities;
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

                // الحصول على معلومات المستخدم الحالي
                var currentUser = await _userManager.GetUserAsync(user);
                if (currentUser == null)
                    throw new UnauthorizedAccessException("User not authenticated");

                var currentUserRoles = await _userManager.GetRolesAsync(currentUser);
                var currentUserRole = currentUserRoles.FirstOrDefault() ?? "Patient";

                // التحقق من صلاحيات المريض
                if (currentUserRole == "Patient")
                {
                    var patient = await _patientRepository.GetByUserIdAsync(currentUser.Id);
                    if (patient == null)
                    {
                        _logger.LogWarning("Patient profile not found for user ID: {UserId}", currentUser.Id);
                        throw new KeyNotFoundException("Patient profile not found. Please complete your profile first.");
                    }

                    // المريض لا يمكنه حجز موعد إلا لنفسه
                    if (createAppointmentDto.PatientId != patient.Id)
                    {
                        _logger.LogWarning("Patient {PatientId} attempted to book appointment for another patient {TargetPatientId}",
                            patient.Id, createAppointmentDto.PatientId);
                        throw new UnauthorizedAccessException("You can only book appointments for yourself.");
                    }
                }
                else if (currentUserRole != "Admin" && currentUserRole != "Secretary")
                {
                    // إذا كان المستخدم ليس Admin أو Secretary أو Patient
                    throw new UnauthorizedAccessException("You don't have permission to create appointments.");
                }

                // التحقق من وجود الطبيب
                var doctor = await _doctorRepository.GetByIdAsync(createAppointmentDto.DoctorId);
                if (doctor == null)
                {
                    _logger.LogWarning("Doctor with ID {DoctorId} not found", createAppointmentDto.DoctorId);
                    throw new KeyNotFoundException($"Doctor with ID {createAppointmentDto.DoctorId} not found.");
                }

                // التحقق من وجود المريض
                var patientForAppointment = await _patientRepository.GetByIdAsync(createAppointmentDto.PatientId);
                if (patientForAppointment == null)
                {
                    _logger.LogWarning("Patient with ID {PatientId} not found", createAppointmentDto.PatientId);
                    throw new KeyNotFoundException($"Patient with ID {createAppointmentDto.PatientId} not found.");
                }

                // التحقق من توفر الوقت
                var isTimeSlotAvailable = await _appointmentRepository.IsTimeSlotAvailableAsync(
                    createAppointmentDto.DoctorId,
                    createAppointmentDto.AppointmentDate,
                    createAppointmentDto.StartTime,
                    createAppointmentDto.EndTime);

                if (!isTimeSlotAvailable)
                {
                    _logger.LogWarning("Time slot not available for doctor {DoctorId} on {Date} at {StartTime}",
                        createAppointmentDto.DoctorId, createAppointmentDto.AppointmentDate, createAppointmentDto.StartTime);
                    throw new InvalidOperationException("This time slot is not available. Please choose another time.");
                }

                // التحقق من صحة التاريخ والوقت
                if (createAppointmentDto.AppointmentDate.Date < DateTime.Today)
                {
                    throw new ArgumentException("Appointment date cannot be in the past.");
                }

                if (createAppointmentDto.StartTime >= createAppointmentDto.EndTime)
                {
                    throw new ArgumentException("End time must be after start time.");
                }

                // إنشاء رقم موعد فريد
                var appointmentNumber = GenerateAppointmentNumber();

                // إنشاء الموعد
                var appointment = new Appointment
                {
                    Id = Guid.NewGuid(),
                    AppointmentNumber = appointmentNumber,
                    PatientId = createAppointmentDto.PatientId,
                    DoctorId = createAppointmentDto.DoctorId,
                    AppointmentDate = createAppointmentDto.AppointmentDate,
                    StartTime = createAppointmentDto.StartTime,
                    EndTime = createAppointmentDto.EndTime,
                    AppointmentType = createAppointmentDto.AppointmentType ?? "General Checkup",
                    Description = createAppointmentDto.Description,
                    Reason = createAppointmentDto.Reason,
                    Notes = createAppointmentDto.Notes,
                    Status = "Scheduled",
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

                // الحصول على الموعد المحدث مع بيانات التنقل
                var createdAppointment = await _appointmentRepository.GetByIdAsync(appointment.Id);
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
                throw new ApplicationException("An error occurred while creating appointment. Please try again.");
            }
        }

        public async Task<AppointmentDto> UpdateAppointmentAsync(Guid id, UpdateAppointmentDto updateAppointmentDto, ClaimsPrincipal user)
        {
            try
            {
                _logger.LogInformation("Updating appointment with ID: {AppointmentId}", id);

                // الحصول على الموعد الحالي
                var existingAppointment = await _appointmentRepository.GetByIdAsync(id);
                if (existingAppointment == null)
                {
                    throw new KeyNotFoundException($"Appointment with ID {id} not found.");
                }

                // التحقق من الصلاحيات - فقط Admin و Secretary يمكنهم التعديل
                var currentUser = await _userManager.GetUserAsync(user);
                if (currentUser == null)
                    throw new UnauthorizedAccessException("User not authenticated");

                var currentUserRoles = await _userManager.GetRolesAsync(currentUser);
                if (!currentUserRoles.Any(r => r == "Admin" || r == "Secretary"))
                {
                    throw new UnauthorizedAccessException("You don't have permission to update appointments.");
                }

                // التحقق من وجود الطبيب
                var doctor = await _doctorRepository.GetByIdAsync(updateAppointmentDto.DoctorId);
                if (doctor == null)
                {
                    throw new KeyNotFoundException($"Doctor with ID {updateAppointmentDto.DoctorId} not found.");
                }

                // التحقق من توفر الوقت (استثناء الموعد الحالي)
                var isTimeSlotAvailable = await _appointmentRepository.IsTimeSlotAvailableAsync(
                    updateAppointmentDto.DoctorId,
                    updateAppointmentDto.AppointmentDate,
                    updateAppointmentDto.StartTime,
                    updateAppointmentDto.EndTime,
                    id); // استثناء الموعد الحالي

                if (!isTimeSlotAvailable)
                {
                    throw new InvalidOperationException("The selected time slot is not available.");
                }

                // التحقق من صحة الوقت
                if (updateAppointmentDto.StartTime >= updateAppointmentDto.EndTime)
                {
                    throw new ArgumentException("End time must be after start time.");
                }

                // تحديث بيانات الموعد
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
                throw new ApplicationException("An error occurred while updating appointment.");
            }
        }

        public async Task<AppointmentDto> GetAppointmentByIdAsync(Guid id, ClaimsPrincipal user)
        {
            try
            {
                _logger.LogInformation("Getting appointment by ID: {AppointmentId}", id);

                var appointment = await _appointmentRepository.GetByIdAsync(id);
                if (appointment == null)
                {
                    throw new KeyNotFoundException($"Appointment with ID {id} not found.");
                }

                // التحقق من الصلاحيات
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
                throw new ApplicationException("An error occurred while retrieving appointment.");
            }
        }

        public async Task<IEnumerable<AppointmentDto>> GetAllAppointmentsAsync(ClaimsPrincipal user)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(user);
                if (currentUser == null)
                    throw new UnauthorizedAccessException("User not authenticated");

                var currentUserRoles = await _userManager.GetRolesAsync(currentUser);

                // فقط Admin و Secretary و Doctor يمكنهم رؤية جميع المواعيد
                if (!currentUserRoles.Any(r => r == "Admin" || r == "Secretary" || r == "Doctor"))
                {
                    throw new UnauthorizedAccessException("You don't have permission to view all appointments.");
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
                throw new ApplicationException("An error occurred while retrieving appointments.");
            }
        }

        public async Task<IEnumerable<AppointmentDto>> GetCurrentUserAppointmentsAsync(ClaimsPrincipal user)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(user);
                if (currentUser == null)
                    throw new UnauthorizedAccessException("User not authenticated");

                var currentUserRoles = await _userManager.GetRolesAsync(currentUser);
                var primaryRole = currentUserRoles.FirstOrDefault() ?? "Patient";

                IEnumerable<Appointment> appointments;

                if (primaryRole == "Patient")
                {
                    var patient = await _patientRepository.GetByUserIdAsync(currentUser.Id);
                    if (patient == null)
                        throw new KeyNotFoundException("Patient profile not found.");

                    appointments = await _appointmentRepository.GetAppointmentsByPatientAsync(patient.Id);
                }
                else if (primaryRole == "Doctor")
                {
                    var doctor = await _doctorRepository.GetByUserIdAsync(currentUser.Id);
                    if (doctor == null)
                        throw new KeyNotFoundException("Doctor profile not found.");

                    appointments = await _appointmentRepository.GetAppointmentsByDoctorAsync(doctor.Id);
                }
                else
                {
                    // Admin و Secretary يرون جميع المواعيد
                    appointments = await _appointmentRepository.GetAllAsync();
                }

                return _mapper.Map<IEnumerable<AppointmentDto>>(appointments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting current user appointments");
                throw new ApplicationException("An error occurred while retrieving your appointments.");
            }
        }

        public async Task<IEnumerable<AppointmentDto>> GetTodayAppointmentsAsync(ClaimsPrincipal user)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(user);
                if (currentUser == null)
                    throw new UnauthorizedAccessException("User not authenticated");

                var currentUserRoles = await _userManager.GetRolesAsync(currentUser);

                // فقط Admin و Secretary و Doctor يمكنهم رؤية مواعيد اليوم
                if (!currentUserRoles.Any(r => r == "Admin" || r == "Secretary" || r == "Doctor"))
                {
                    throw new UnauthorizedAccessException("You don't have permission to view today's appointments.");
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
                throw new ApplicationException("An error occurred while retrieving today's appointments.");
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

                // التحقق من الصلاحيات
                await CheckCancelPermissionAsync(appointment, user);

                // التحقق من إمكانية الإلغاء
                if (appointment.AppointmentDate.Date < DateTime.Today.Date)
                    throw new InvalidOperationException("Cannot cancel past appointments.");

                if (appointment.IsCancelled)
                    throw new InvalidOperationException("Appointment is already cancelled.");

                if (appointment.IsCompleted)
                    throw new InvalidOperationException("Cannot cancel completed appointments.");

                // إلغاء الموعد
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
                throw new ApplicationException("An error occurred while cancelling appointment.");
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

                // التحقق من الصلاحيات - فقط Admin و Doctor المعين يمكنهم إكمال الموعد
                var currentUser = await _userManager.GetUserAsync(user);
                if (currentUser == null)
                    throw new UnauthorizedAccessException("User not authenticated");

                var currentUserRoles = await _userManager.GetRolesAsync(currentUser);
                var isAdmin = currentUserRoles.Contains("Admin");
                var isDoctor = currentUserRoles.Contains("Doctor");

                if (!isAdmin && !isDoctor)
                    throw new UnauthorizedAccessException("You don't have permission to complete appointments.");

                if (isDoctor)
                {
                    var doctor = await _doctorRepository.GetByUserIdAsync(currentUser.Id);
                    if (doctor == null || appointment.DoctorId != doctor.Id)
                        throw new UnauthorizedAccessException("You can only complete your own appointments.");
                }

                // التحقق من إمكانية الإكمال
                if (appointment.IsCompleted)
                    throw new InvalidOperationException("Appointment is already completed.");

                if (appointment.IsCancelled)
                    throw new InvalidOperationException("Cannot complete cancelled appointments.");

                // إكمال الموعد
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
                throw new ApplicationException("An error occurred while completing appointment.");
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
                throw new ApplicationException("An error occurred while checking time slot availability.");
            }
        }

        // دفع مساعد للتحقق من صلاحيات الوصول إلى الموعد
        private async Task CheckAppointmentAccessPermissionAsync(Appointment appointment, ClaimsPrincipal user)
        {
            var currentUser = await _userManager.GetUserAsync(user);
            if (currentUser == null)
                throw new UnauthorizedAccessException("User not authenticated");

            var currentUserRoles = await _userManager.GetRolesAsync(currentUser);

            // Admin و Secretary يمكنهم رؤية كل المواعيد
            if (currentUserRoles.Any(r => r == "Admin" || r == "Secretary"))
                return;

            // Doctor يمكنه رؤية مواعيده فقط
            if (currentUserRoles.Contains("Doctor"))
            {
                var doctor = await _doctorRepository.GetByUserIdAsync(currentUser.Id);
                if (doctor != null && appointment.DoctorId == doctor.Id)
                    return;
            }

            // Patient يمكنه رؤية مواعيده فقط
            if (currentUserRoles.Contains("Patient"))
            {
                var patient = await _patientRepository.GetByUserIdAsync(currentUser.Id);
                if (patient != null && appointment.PatientId == patient.Id)
                    return;
            }

            throw new UnauthorizedAccessException("You don't have permission to view this appointment.");
        }

        // دفع مساعد للتحقق من صلاحيات الإلغاء
        private async Task CheckCancelPermissionAsync(Appointment appointment, ClaimsPrincipal user)
        {
            var currentUser = await _userManager.GetUserAsync(user);
            if (currentUser == null)
                throw new UnauthorizedAccessException("User not authenticated");

            var currentUserRoles = await _userManager.GetRolesAsync(currentUser);

            // Admin و Secretary يمكنهم إلغاء أي موعد
            if (currentUserRoles.Any(r => r == "Admin" || r == "Secretary"))
                return;

            // Doctor يمكنه إلغاء مواعيده فقط
            if (currentUserRoles.Contains("Doctor"))
            {
                var doctor = await _doctorRepository.GetByUserIdAsync(currentUser.Id);
                if (doctor != null && appointment.DoctorId == doctor.Id)
                    return;
            }

            // Patient يمكنه إلغاء مواعيده فقط
            if (currentUserRoles.Contains("Patient"))
            {
                var patient = await _patientRepository.GetByUserIdAsync(currentUser.Id);
                if (patient != null && appointment.PatientId == patient.Id)
                    return;
            }

            throw new UnauthorizedAccessException("You don't have permission to cancel this appointment.");
        }

        // توليد رقم موعد فريد
        private string GenerateAppointmentNumber()
        {
            var datePart = DateTime.Now.ToString("yyyyMMdd");
            var randomPart = Guid.NewGuid().ToString().Substring(0, 6).ToUpper();
            return $"APT-{datePart}-{randomPart}";
        }

        // وظائف إضافية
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
                throw new ApplicationException("An error occurred while retrieving upcoming appointments.");
            }
        }

        public async Task<AppointmentStatisticsDto> GetAppointmentStatisticsAsync(ClaimsPrincipal user)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(user);
                if (currentUser == null)
                    throw new UnauthorizedAccessException("User not authenticated");

                var currentUserRoles = await _userManager.GetRolesAsync(currentUser);
                if (!currentUserRoles.Any(r => r == "Admin" || r == "Secretary" || r == "Doctor"))
                {
                    throw new UnauthorizedAccessException("You don't have permission to view statistics.");
                }

                var statistics = await _appointmentRepository.GetAppointmentStatisticsAsync();
                return _mapper.Map<AppointmentStatisticsDto>(statistics);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting appointment statistics");
                throw new ApplicationException("An error occurred while retrieving appointment statistics.");
            }
        }
        public async Task<IEnumerable<AppointmentDto>> GetFilteredAppointmentsAsync(AppointmentFilterDto filter, ClaimsPrincipal user)
        {
            try
            {
                _logger.LogInformation("Getting filtered appointments");

                var currentUser = await _userManager.GetUserAsync(user);
                if (currentUser == null)
                    throw new UnauthorizedAccessException("User not authenticated");

                var currentUserRoles = await _userManager.GetRolesAsync(currentUser);

                // Only Admin, Secretary, and Doctor can filter appointments
                if (!currentUserRoles.Any(r => r == "Admin" || r == "Secretary" || r == "Doctor"))
                {
                    throw new UnauthorizedAccessException("You don't have permission to filter appointments.");
                }

                // If Doctor, filter only their appointments
                if (currentUserRoles.Contains("Doctor"))
                {
                    var doctor = await _doctorRepository.GetByUserIdAsync(currentUser.Id);
                    if (doctor != null)
                    {
                        filter.DoctorId = doctor.Id; // Force filter to only show doctor's appointments
                    }
                }
                AppointmentFilteerDto mapping = new AppointmentFilteerDto
                {
                    StartDate = filter.StartDate,
                    EndDate = filter.EndDate,
                    DoctorId = filter.DoctorId,
                    PatientId = filter.PatientId,
                    Status = filter.Status,
                    AppointmentType = filter.AppointmentType,
                    
                };
                // Get filtered appointments from repository
                var appointments = await _appointmentRepository.GetFilteredAppointmentsAsync(mapping);

                return _mapper.Map<IEnumerable<AppointmentDto>>(appointments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting filtered appointments");
                throw new ApplicationException("An error occurred while retrieving filtered appointments.");
            }
        }

        public async Task<bool> CheckAvailabilityAsync(Guid doctorId, DateTime date, TimeSpan startTime, TimeSpan endTime)
        {
            try
            {
                _logger.LogInformation("Checking availability for doctor {DoctorId} on {Date} from {StartTime} to {EndTime}",
                    doctorId, date, startTime, endTime);

                // Check if doctor exists
                var doctor = await _doctorRepository.GetByIdAsync(doctorId);
                if (doctor == null)
                {
                    _logger.LogWarning("Doctor with ID {DoctorId} not found", doctorId);
                    throw new KeyNotFoundException($"Doctor with ID {doctorId} not found.");
                }

                // Check if date is in the past
                if (date.Date < DateTime.Today)
                {
                    return false;
                }

                // Check working hours (assuming 9 AM to 5 PM)
                if (startTime < new TimeSpan(9, 0, 0) || endTime > new TimeSpan(17, 0, 0))
                {
                    _logger.LogWarning("Time slot {StartTime}-{EndTime} is outside working hours", startTime, endTime);
                    return false;
                }

                // Check if time slot is valid (at least 30 minutes)
                if ((endTime - startTime).TotalMinutes < 30)
                {
                    _logger.LogWarning("Time slot {StartTime}-{EndTime} is less than 30 minutes", startTime, endTime);
                    return false;
                }

                // Check for conflicts with existing appointments
                return await IsTimeSlotAvailableAsync(doctorId, date, startTime, endTime);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking availability for doctor {DoctorId}", doctorId);
                throw new ApplicationException("An error occurred while checking availability.");
            }
        }

        public async Task<IEnumerable<AppointmentSlotDto>> GetAvailableSlotsAsync(Guid doctorId, DateTime date, ClaimsPrincipal user)
        {
            try
            {
                _logger.LogInformation("Getting available slots for doctor {DoctorId} on {Date}", doctorId, date);

                var currentUser = await _userManager.GetUserAsync(user);
                if (currentUser == null)
                    throw new UnauthorizedAccessException("User not authenticated");

                var currentUserRoles = await _userManager.GetRolesAsync(currentUser);
                if (!currentUserRoles.Any(r => r == "Admin" || r == "Secretary" || r == "Patient" || r == "Doctor"))
                {
                    throw new UnauthorizedAccessException("You don't have permission to view available slots.");
                }

                // Load doctor with schedules
                var doctor = await _doctorRepository.GetDoctorWithSchedulesAsync(doctorId);
                if (doctor == null)
                {
                    throw new KeyNotFoundException($"Doctor with ID {doctorId} not found.");
                }

                // Check if date is in the past
                if (date.Date < DateTime.Today)
                {
                    return Enumerable.Empty<AppointmentSlotDto>();
                }

                // Find schedule for this day of week
                var schedule = doctor.Schedules.FirstOrDefault(s => s.DayOfWeek == date.DayOfWeek && s.IsWorking);
                if (schedule == null)
                {
                    _logger.LogInformation("Doctor {DoctorId} has no working schedule for {DayOfWeek}", doctorId, date.DayOfWeek);
                    return Enumerable.Empty<AppointmentSlotDto>();
                }

                var slots = new List<AppointmentSlotDto>();
                var startTime = schedule.StartTime;
                var endTime = schedule.EndTime;
                var slotDuration = TimeSpan.FromMinutes(schedule.SlotDuration > 0 ? schedule.SlotDuration : 30);

                for (var time = startTime; time + slotDuration <= endTime; time = time.Add(slotDuration))
                {
                    var slotEnd = time.Add(slotDuration);

                    // Check if this slot is available
                    var isAvailable = await IsTimeSlotAvailableAsync(doctorId, date, time, slotEnd);

                    slots.Add(new AppointmentSlotDto
                    {
                        DoctorId = doctorId,
                        DoctorName = doctor.User != null ? $"Dr. {doctor.User.firstname} {doctor.User.lastname}" : doctor.Name,
                        Date = date,
                        StartTime = time,
                        EndTime = slotEnd,
                        IsAvailable = isAvailable,
                        BookedAppointmentId = null,
                        BookedPatientName = null
                    });
                }

                _logger.LogInformation("Generated {Count} time slots for doctor {DoctorId} on {Date}", slots.Count, doctorId, date);
                return slots;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting available slots for doctor {DoctorId}", doctorId);
                throw new ApplicationException("An error occurred while retrieving available time slots.");
            }
        }

    }
}