using AutoMapper;
using ClinicManagement.Application.Contracts;
using ClinicManagement.Application.DTOs;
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
                // تحقق من authentication أولاً
                if (user == null || user.Identity == null || !user.Identity.IsAuthenticated)
                {
                    throw new UnauthorizedAccessException("User is not authenticated.");
                }

                var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier) ??
                                 user.FindFirst("sub") ??
                                 user.FindFirst("userId");

                if (userIdClaim != null)
                {
                    _logger.LogInformation("User ID claim found: {ClaimValue}", userIdClaim.Value);

                    if (Guid.TryParse(userIdClaim.Value, out Guid userId))
                    {
                        return userId; // ✅ صح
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
                    throw new UnauthorizedAccessException("User email not found in claims.");
                }

                var currentUser = await _userManager.FindByEmailAsync(emailClaim.Value);
                if (currentUser == null)
                {
                    _logger.LogWarning("User not found for email: {Email}", emailClaim.Value);
                    throw new UnauthorizedAccessException("User not found.");
                }

                // ✅ الصح: ترجع الـ Guid مباشر
                return currentUser.Id; // ده صح لأن currentUser.Id بيكون Guid
            }
            catch (UnauthorizedAccessException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting current user ID");
                throw new UnauthorizedAccessException("Error retrieving user information.");
            }
        }

        private async Task<string> GetCurrentUserRoleAsync(ClaimsPrincipal user)
        {
            try
            {
                if (user == null || user.Identity == null || !user.Identity.IsAuthenticated)
                {
                    return "Patient"; // Default role for unauthenticated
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
                    return "Patient"; // Default role
                }

                var currentUser = await _userManager.FindByEmailAsync(emailClaim.Value);
                if (currentUser == null)
                {
                    return "Patient"; // Default role
                }

                var roles = await _userManager.GetRolesAsync(currentUser);
                return roles.FirstOrDefault() ?? "Patient";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting current user role, returning default 'Patient' role");
                return "Patient"; // Default role in case of error
            }
        }
        public async Task<PatientDto> CreatePatientForCurrentUserAsync(CreatePatientDto createPatientDto, ClaimsPrincipal user)
        {
            var userId = await GetCurrentUserIdAsync(user);
            if (userId ==null)
            {
                throw new UnauthorizedAccessException("User not authenticated");
            }

            // التحقق إذا كان المستخدم لديه profile مسبقاً
            var existingPatient = await _patientRepository.GetByUserIdAsync(userId);
            if (existingPatient != null)
            {
                throw new InvalidOperationException("Patient profile already exists");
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
                if (currentUserRole == "Patient" && patient.UserId != currentUserId)
                {
                    throw new UnauthorizedAccessException("You can only view your own patient profile");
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
                throw new ApplicationException("An error occurred while retrieving patient data");
            }
        }

        public async Task<PatientDto> GetCurrentPatientAsync(ClaimsPrincipal user)
        {
            try
            {
                if (user == null || user.Identity == null || !user.Identity.IsAuthenticated)
                {
                    throw new UnauthorizedAccessException("User is not authenticated.");
                }
                var currentUserId = await GetCurrentUserIdAsync(user);
                var currentUserRole = await GetCurrentUserRoleAsync(user);

                _logger.LogInformation("Getting current patient for user ID: {UserId} with role: {Role}",
                    currentUserId, currentUserRole);

                // إذا كان Admin وليس Patient، اسمح له بالوصول ولكن كن واضحاً
                if (currentUserRole == "Admin")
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
                throw new ApplicationException("An error occurred while retrieving your patient data");
            }
        }
        public async Task<PatientDto> GetOrCreateCurrentPatientAsync(ClaimsPrincipal user)
        {
            try
            {
                if (user == null || user.Identity == null || !user.Identity.IsAuthenticated)
                {
                    throw new UnauthorizedAccessException("User is not authenticated.");
                }

                var currentUserId = await GetCurrentUserIdAsync(user);
                _logger.LogInformation("Getting or creating patient for user ID: {UserId}", currentUserId);

                // محاولة الحصول على الـ profile الموجود
                var patient = await _patientRepository.GetByUserIdAsync(currentUserId);
                if (patient != null)
                {
                    return _mapper.Map<PatientDto>(patient);
                }

                // إذا لم يوجد، إنشاء profile تلقائياً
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

                // إذا لم يكن هناك اسم، استخدم جزء من الإيميل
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
                throw new ApplicationException("Failed to create automatic patient profile");
            }
        }
        public async Task<IEnumerable<PatientDto>> GetAllPatientsAsync(ClaimsPrincipal user)
        {
            try
            {
                var currentUserRole = await GetCurrentUserRoleAsync(user);
                if (currentUserRole != "Admin" && currentUserRole != "Secretary")
                {
                    throw new UnauthorizedAccessException("You don't have permission to view all patients");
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
                throw new ApplicationException("An error occurred while retrieving patients data");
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

                // Set UserId from current user only for Patient role (self-registration)
                if (currentUserRole == "Patient")
                {
                    createPatientDto.UserId = currentUserId;

                    // Check if patient profile already exists
                    var existingPatient = await _patientRepository.GetByUserIdAsync(currentUserId);
                    if (existingPatient != null)
                    {
                        throw new InvalidOperationException("Patient profile already exists for this user");
                    }
                }

                var patient = _mapper.Map<Patient>(createPatientDto);
                patient.CreatedAt = DateTime.UtcNow;

                // Admin-created patients are not linked to a user account
                if (currentUserRole != "Patient")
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
                throw new ApplicationException("An error occurred while creating patient profile");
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

                // Authorization check
                if (currentUserRole == "Patient" && patient.UserId != currentUserId)
                {
                    throw new UnauthorizedAccessException("You can only update your own patient profile");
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
                throw new ApplicationException("An error occurred while updating patient profile");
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
                if (currentUserRole != "Admin")
                {
                    throw new UnauthorizedAccessException("Only administrators can delete patient profiles");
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
                throw new ApplicationException("An error occurred while deleting patient profile");
            }
        }

        public async Task<IEnumerable<PatientDto>> SearchPatientsAsync(string searchTerm, ClaimsPrincipal user)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(searchTerm) || searchTerm.Length < 2)
                {
                    throw new ArgumentException("Search term must be at least 2 characters long");
                }

                var currentUserRole = await GetCurrentUserRoleAsync(user);
                if (currentUserRole != "Admin" && currentUserRole != "Doctor")
                {
                    throw new UnauthorizedAccessException("You don't have permission to search patients");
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
                throw new ApplicationException("An error occurred while searching patients");
            }
        }

        public async Task<int> GetPatientsCountAsync(ClaimsPrincipal user)
        {
            try
            {
                var currentUserRole = await GetCurrentUserRoleAsync(user);
                if (currentUserRole != "Admin" && currentUserRole != "Secretary")
                {
                    throw new UnauthorizedAccessException("Only administrators or secretaries can view total patients count");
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
                throw new ApplicationException("An error occurred while retrieving patients count");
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
                if (currentUserRole != "Admin" && currentUserRole != "Secretary")
                {
                    _logger.LogWarning("User with role {UserRole} attempted to quick create patient", currentUserRole);
                    throw new UnauthorizedAccessException("Only administrators or secretaries can quick-create patient profiles");
                }

                // Check if user already exists
                var existingUser = await _userManager.FindByEmailAsync(createPatientDto.Email);
                Guid userId;

                if (existingUser == null)
                {
                    // Create new ApplicationUser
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

                    await _userManager.AddToRoleAsync(newUser, "Patient");
                    userId = newUser.Id;
                    _logger.LogInformation("Created new user account {UserId} for patient", userId);
                }
                else
                {
                    userId = existingUser.Id;
                    _logger.LogInformation("Using existing user account {UserId} for patient", userId);

                    // Check if patient profile already exists for this user
                    var existingPatient = await _patientRepository.GetByUserIdAsync(userId);
                    if (existingPatient != null)
                    {
                        throw new InvalidOperationException("Patient profile already exists for this email");
                    }
                }

                // Create Patient Profile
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
                throw new ApplicationException("An error occurred while quick-creating the patient profile.");
            }
        }
    }
}