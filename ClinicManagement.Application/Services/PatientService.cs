using AutoMapper;
using ClinicManagement.Application.Contracts;
using ClinicManagement.Application.DTOs;
using ClinicManagement.Domain.Constants;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.IRepository;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace ClinicManagement.Application.Services
{
    public class PatientService : IPatientService
    {
        private readonly IPatientRepository _patientRepository;
        private readonly IMapper _mapper;
        private readonly ILogger<PatientService> _logger;
        private readonly IApplicationUserManager _userManager;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public PatientService(
            IPatientRepository patientRepository,
            IMapper mapper,
            ILogger<PatientService> logger,
            IApplicationUserManager userManager,
            IHttpContextAccessor httpContextAccessor)
        {
            _patientRepository = patientRepository;
            _mapper = mapper;
            _logger = logger;
            _userManager = userManager;
            _httpContextAccessor = httpContextAccessor;
        }
        public async Task<List<SelectListItem>> GetPatientsAsSelectListAsync(ClaimsPrincipal user)
        {
            var patients = await GetAllPatientsAsync(user);

            return patients.Select(p => new SelectListItem
            {
                Value = p.Id.ToString(),
                Text = $"{p.FirstName} {p.LastName} - {p.Email}",
                Selected = false
            }).ToList();
        }

        private async Task<Guid> GetCurrentUserIdAsync(ClaimsPrincipal user)
        {
            try
            {
                if (user == null || user.Identity == null || !user.Identity.IsAuthenticated)
                {
                    throw new UnauthorizedAccessException(ExceptionMessages.UserNotAuthenticated);
                }

                var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier) ??
                                 user.FindFirst("sub") ??
                                 user.FindFirst("userId");

                if (userIdClaim != null)
                {
                    _logger.LogInformation("User ID claim found: {ClaimValue}", userIdClaim.Value);

                    if (Guid.TryParse(userIdClaim.Value, out Guid userId))
                    {
                        return userId;
                    }
                    else
                    {
                        _logger.LogWarning("User ID claim is not a valid GUID: {ClaimValue}", userIdClaim.Value);
                    }
                }

                // Use email as fallback
                var emailClaim = user.FindFirst(ClaimTypes.Email);
                if (emailClaim == null)
                {
                    _logger.LogWarning("No email claim found");
                    throw new UnauthorizedAccessException(ExceptionMessages.UserEmailNotFound);
                }

                var currentUser = await _userManager.FindByEmailAsync(emailClaim.Value);
                if (currentUser == null)
                {
                    _logger.LogWarning("User not found for email: {Email}", emailClaim.Value);
                    throw new UnauthorizedAccessException(ExceptionMessages.UserNotFound);
                }

                return currentUser.Id;
            }
            catch (UnauthorizedAccessException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting current user ID");
                throw new UnauthorizedAccessException(ExceptionMessages.ErrorRetrievingUser);
            }
        }

        private async Task<string> GetCurrentUserRoleAsync(ClaimsPrincipal user)
        {
            try
            {
                if (user == null || user.Identity == null || !user.Identity.IsAuthenticated)
                {
                    return Roles.Patient; // Default role for unauthenticated
                }

                // Try to get role from claims first
                var roleClaim = user.FindFirst(ClaimTypes.Role) ??
                               user.FindFirst("role");

                if (roleClaim != null)
                {
                    return roleClaim.Value;
                }

                // Fallback to database lookup
                var emailClaim = user.FindFirst(ClaimTypes.Email);
                if (emailClaim == null)
                {
                    return Roles.Patient; // Default role
                }

                var currentUser = await _userManager.FindByEmailAsync(emailClaim.Value);
                if (currentUser == null)
                {
                    return Roles.Patient; // Default role
                }

                var roles = await _userManager.GetRolesAsync(currentUser);
                return roles.FirstOrDefault() ?? Roles.Patient;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting current user role, returning default 'Patient' role");
                return Roles.Patient; // Default role in case of error
            }
        }
        public async Task<PatientDto> CreatePatientForCurrentUserAsync(CreatePatientDto createPatientDto, ClaimsPrincipal user)
        {
            var userId = await GetCurrentUserIdAsync(user);
            if (userId ==null)
            {
                throw new UnauthorizedAccessException(ExceptionMessages.NotAuthenticatedShort);
            }

            var existingPatient = await _patientRepository.GetByUserIdAsync(userId);
            if (existingPatient != null)
            {
                throw new InvalidOperationException(ExceptionMessages.PatientProfileExists);
            }

            var patient = _mapper.Map<Patient>(createPatientDto);
            patient.CreatedAt = DateTime.UtcNow;
            patient.UpdatedAt = DateTime.UtcNow;

            await _patientRepository.AddAsync(patient);
            return _mapper.Map<PatientDto>(patient);
        }

        public async Task<PatientDto> GetPatientByIdAsync(Guid id, ClaimsPrincipal user)
        {
            try
            {
                _logger.LogInformation("Attempting to get patient by ID: {PatientId}", id);

                var patient = await _patientRepository.GetPatientWithDetailsAsync(id);
                if (patient == null)
                {
                    throw new KeyNotFoundException($"Patient with ID {id} not found");
                }

                var currentUserId = await GetCurrentUserIdAsync(user);
                var currentUserRole = await GetCurrentUserRoleAsync(user);

                // Authorization check
                if (currentUserRole == Roles.Patient && patient.UserId != currentUserId)
                {
                    throw new UnauthorizedAccessException(ExceptionMessages.ViewOwnProfile);
                }

                return _mapper.Map<PatientDto>(patient);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Patient with ID {PatientId} not found", id);
                throw;
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized access to patient {PatientId}", id);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting patient by ID: {PatientId}", id);
                throw new ApplicationException(ExceptionMessages.ErrorRetrievingPatient);
            }
        }

        public async Task<PatientDto> GetCurrentPatientAsync(ClaimsPrincipal user)
        {
            try
            {
                if (user == null || user.Identity == null || !user.Identity.IsAuthenticated)
                {
                    throw new UnauthorizedAccessException(ExceptionMessages.UserNotAuthenticated);
                }
                var currentUserId = await GetCurrentUserIdAsync(user);
                var currentUserRole = await GetCurrentUserRoleAsync(user);

                _logger.LogInformation("Getting current patient for user ID: {UserId} with role: {Role}",
                    currentUserId, currentUserRole);

                if (currentUserRole == Roles.Admin)
                {
                    _logger.LogInformation("Admin user accessing patient data - may not have patient profile");
                }

                var patient = await _patientRepository.GetByUserIdAsync(currentUserId);
                if (patient == null)
                {
                    _logger.LogWarning("Patient profile not found for user ID: {UserId} with role: {Role}",
                        currentUserId, currentUserRole);

                    return null;
                }

                return _mapper.Map<PatientDto>(patient);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Patient profile not found for current user");
                throw;
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized access to current patient");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting current patient data");
                throw new ApplicationException(ExceptionMessages.ErrorRetrievingYourPatientData);
            }
        }
        public async Task<PatientDto> GetOrCreateCurrentPatientAsync(ClaimsPrincipal user)
        {
            try
            {
                if (user == null || user.Identity == null || !user.Identity.IsAuthenticated)
                {
                    throw new UnauthorizedAccessException(ExceptionMessages.UserNotAuthenticated);
                }

                var currentUserId = await GetCurrentUserIdAsync(user);
                _logger.LogInformation("Getting or creating patient for user ID: {UserId}", currentUserId);

                var patient = await _patientRepository.GetByUserIdAsync(currentUserId);
                if (patient != null)
                {
                    return _mapper.Map<PatientDto>(patient);
                }

                _logger.LogInformation("Creating automatic patient profile for user ID: {UserId}", currentUserId);
                return await CreateAutomaticPatientProfileAsync(currentUserId, user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetOrCreateCurrentPatientAsync for user");
                throw;
            }
        }

        private async Task<PatientDto> CreateAutomaticPatientProfileAsync(Guid userId, ClaimsPrincipal user)
        {
            try
            {
                var userEmail = user.FindFirstValue(ClaimTypes.Email);
                var userName = user.FindFirstValue(ClaimTypes.Name);

                if (string.IsNullOrEmpty(userName) && !string.IsNullOrEmpty(userEmail))
                {
                    userName = userEmail.Split('@')[0];
                }

                var patient = new Patient
                {
                    UserId = userId,
                    FirstName = userName?.Split(' ').FirstOrDefault() ?? "User",
                    LastName = userName?.Split(' ').LastOrDefault() ?? "Patient",
                    Email = userEmail ?? $"{userId}@temp.com",
                    Phone = user.FindFirstValue(ClaimTypes.MobilePhone) ?? "000-000-0000",
                    BirthDate = DateTime.Now.AddYears(-25), // Default age 25
                    Gender = "Unknown",
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                await _patientRepository.AddAsync(patient);
                await _patientRepository.SaveChangesAsync();

                _logger.LogInformation("Automatic patient profile created with ID: {PatientId}", patient.Id);
                return _mapper.Map<PatientDto>(patient);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating automatic patient profile for user ID: {UserId}", userId);
                throw new ApplicationException(ExceptionMessages.ErrorCreatingAutoProfile);
            }
        }
        public async Task<IEnumerable<PatientDto>> GetAllPatientsAsync(ClaimsPrincipal user)
        {
            try
            {
                var currentUserRole = await GetCurrentUserRoleAsync(user);
                if (currentUserRole != Roles.Admin && currentUserRole != Roles.Secretary)
                {
                    throw new UnauthorizedAccessException(ExceptionMessages.NoPermission);
                }

                var patients = await _patientRepository.GetPatientsWithUserInfoAsync();
                var patientDtos = _mapper.Map<IEnumerable<PatientDto>>(patients);

                _logger.LogInformation("Successfully retrieved {Count} patients", patientDtos.Count());
                return patientDtos;
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized access to all patients");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all patients");
                throw new ApplicationException(ExceptionMessages.ErrorRetrievingPatients);
            }
        }

        public async Task<PatientDto> CreatePatientAsync(CreatePatientDto createPatientDto, ClaimsPrincipal user)
        {
            try
            {
                if (createPatientDto == null)
                {
                    throw new ArgumentNullException(nameof(createPatientDto));
                }

                var currentUserId = await GetCurrentUserIdAsync(user);
                var currentUserRole = await GetCurrentUserRoleAsync(user);

                _logger.LogInformation("Creating patient profile for user ID: {UserId} with role: {Role}",
                    currentUserId, currentUserRole);

                if (currentUserRole == Roles.Patient)
                {
                    createPatientDto.UserId = currentUserId;

                    var existingPatient = await _patientRepository.GetByUserIdAsync(currentUserId);
                    if (existingPatient != null)
                    {
                        throw new InvalidOperationException(ExceptionMessages.PatientExistsForUser);
                    }
                }

                var patient = _mapper.Map<Patient>(createPatientDto);
                patient.CreatedAt = DateTime.UtcNow;

                if (currentUserRole != Roles.Patient)
                {
                    patient.UserId = null;
                }

                await _patientRepository.AddAsync(patient);
                await _patientRepository.SaveChangesAsync();

                _logger.LogInformation("Patient profile created successfully with ID: {PatientId}", patient.Id);
                return _mapper.Map<PatientDto>(patient);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Patient profile already exists");
                throw;
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized patient creation attempt");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating patient profile");
                throw new ApplicationException(ExceptionMessages.ErrorCreatingProfile);
            }
        }

        public async Task UpdatePatientAsync(Guid id, UpdatePatientDto updatePatientDto, ClaimsPrincipal user)
        {
            try
            {
                if (updatePatientDto == null)
                {
                    throw new ArgumentNullException(nameof(updatePatientDto));
                }

                _logger.LogInformation("Updating patient with ID: {PatientId}", id);

                var patient = await _patientRepository.GetByIdAsync(id);
                if (patient == null)
                {
                    throw new KeyNotFoundException($"Patient with ID {id} not found");
                }

                var currentUserId = await GetCurrentUserIdAsync(user);
                var currentUserRole = await GetCurrentUserRoleAsync(user);

                if (currentUserRole == Roles.Patient && patient.UserId != currentUserId)
                {
                    throw new UnauthorizedAccessException(ExceptionMessages.UpdateOwnProfile);
                }

                _mapper.Map(updatePatientDto, patient);
                patient.UpdatedAt = DateTime.UtcNow;

                _patientRepository.Update(patient);
                await _patientRepository.SaveChangesAsync();

                _logger.LogInformation("Patient with ID {PatientId} updated successfully", id);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Patient with ID {PatientId} not found for update", id);
                throw;
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized update attempt for patient {PatientId}", id);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating patient with ID: {PatientId}", id);
                throw new ApplicationException(ExceptionMessages.ErrorUpdatingProfile);
            }
        }

        public async Task DeletePatientAsync(Guid id, ClaimsPrincipal user)
        {
            try
            {
                _logger.LogInformation("Deleting patient with ID: {PatientId}", id);

                var patient = await _patientRepository.GetPatientWithDetailsAsync(id);
                if (patient == null)
                {
                    throw new KeyNotFoundException($"Patient with ID {id} not found");
                }

                var currentUserRole = await GetCurrentUserRoleAsync(user);
                if (currentUserRole != Roles.Admin)
                {
                    throw new UnauthorizedAccessException(ExceptionMessages.AdminOnlyDelete);
                }

                if (patient.Appointments != null && patient.Appointments.Any())
                {
                    throw new InvalidOperationException($"Cannot delete patient '{patient.User?.firstname} {patient.User?.lastname}' because they have {patient.Appointments.Count} existing appointment(s). Please cancel or delete the appointments first.");
                }

                if (patient.MedicalRecords != null && patient.MedicalRecords.Any())
                {
                    throw new InvalidOperationException($"Cannot delete patient '{patient.User?.firstname} {patient.User?.lastname}' because they have {patient.MedicalRecords.Count} existing medical record(s). Please delete the medical records first.");
                }

                _patientRepository.Remove(patient);
                await _patientRepository.SaveChangesAsync();

                _logger.LogInformation("Patient with ID {PatientId} deleted successfully", id);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Patient with ID {PatientId} not found for deletion", id);
                throw;
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized delete attempt for patient {PatientId}", id);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting patient with ID: {PatientId}", id);
                throw new ApplicationException(ExceptionMessages.ErrorDeletingProfile);
            }
        }

        public async Task<IEnumerable<PatientDto>> SearchPatientsAsync(string searchTerm, ClaimsPrincipal user)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(searchTerm) || searchTerm.Length < 2)
                {
                    throw new ArgumentException(ExceptionMessages.SearchMinLength);
                }

                var currentUserRole = await GetCurrentUserRoleAsync(user);
                if (currentUserRole != Roles.Admin && currentUserRole != Roles.Doctor)
                {
                    throw new UnauthorizedAccessException(ExceptionMessages.NoSearchPermission);
                }

                var patients = await _patientRepository.SearchPatientsAsync(searchTerm.Trim());
                return _mapper.Map<IEnumerable<PatientDto>>(patients);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid search term: {SearchTerm}", searchTerm);
                throw;
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized search attempt");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching patients with term: {SearchTerm}", searchTerm);
                throw new ApplicationException(ExceptionMessages.ErrorSearchingPatients);
            }
        }

        public async Task<int> GetPatientsCountAsync(ClaimsPrincipal user)
        {
            try
            {
                var currentUserRole = await GetCurrentUserRoleAsync(user);
                if (currentUserRole != Roles.Admin && currentUserRole != Roles.Secretary)
                {
                    throw new UnauthorizedAccessException(ExceptionMessages.AdminOrSecretaryViewCount);
                }

                var count = await _patientRepository.CountAsync();
                return count;
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized access to patients count");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting patients count");
                throw new ApplicationException(ExceptionMessages.ErrorRetrievingPatientCount);
            }
        }

        public async Task<PatientDto> CreateQuickPatientAsync(CreatePatientDto createPatientDto, ClaimsPrincipal user)
        {
            try
            {
                if (createPatientDto == null)
                {
                    throw new ArgumentNullException(nameof(createPatientDto));
                }

                _logger.LogInformation("Secretary/Admin creating quick patient for email: {Email}", createPatientDto.Email);

                var currentUserRole = await GetCurrentUserRoleAsync(user);
                if (currentUserRole != Roles.Admin && currentUserRole != Roles.Secretary)
                {
                    _logger.LogWarning("User with role {UserRole} attempted to quick create patient", currentUserRole);
                    throw new UnauthorizedAccessException(ExceptionMessages.AdminOrSecretaryQuickCreate);
                }

                var existingUser = await _userManager.FindByEmailAsync(createPatientDto.Email);
                Guid userId;

                if (existingUser == null)
                {
                    var newUser = new ApplicationUser
                    {
                        Id = Guid.NewGuid(),
                        UserName = createPatientDto.Email,
                        Email = createPatientDto.Email,
                        PhoneNumber = createPatientDto.Phone,
                        firstname = createPatientDto.FirstName,
                        lastname = createPatientDto.LastName,
                        Gender = createPatientDto.Gender ?? "Not Specified",
                        NationalId = $"PAT-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString().Substring(0, 8).ToUpper()}",
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow,
                        IsActive = true
                    };

                    var registerResult = await _userManager.RegisterUserAsync(newUser, "Patient@123");
                    if (!registerResult.Succeeded)
                    {
                        var errors = string.Join(", ", registerResult.Errors ?? new List<string>());
                        _logger.LogError("Failed to create user account for patient: {Errors}", errors);
                        throw new ApplicationException($"Failed to create user account: {errors}");
                    }

                    await _userManager.AddToRoleAsync(newUser, Roles.Patient);
                    userId = newUser.Id;
                    _logger.LogInformation("Created new user account {UserId} for patient", userId);
                }
                else
                {
                    userId = existingUser.Id;
                    _logger.LogInformation("Using existing user account {UserId} for patient", userId);

                    var existingPatient = await _patientRepository.GetByUserIdAsync(userId);
                    if (existingPatient != null)
                    {
                        throw new InvalidOperationException(ExceptionMessages.PatientExistsForEmail);
                    }
                }

                var patient = _mapper.Map<Patient>(createPatientDto);
                patient.UserId = userId;
                patient.CreatedAt = DateTime.UtcNow;
                patient.UpdatedAt = DateTime.UtcNow;

                await _patientRepository.AddAsync(patient);
                await _patientRepository.SaveChangesAsync();

                _logger.LogInformation("Patient profile created successfully with ID: {PatientId}", patient.Id);
                return _mapper.Map<PatientDto>(patient);
            }
            catch (Exception ex) when (ex is ArgumentNullException || ex is UnauthorizedAccessException || ex is InvalidOperationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during quick patient creation for email {Email}", createPatientDto?.Email);
                throw new ApplicationException(ExceptionMessages.ErrorQuickCreatingProfile);
            }
        }
    }
}