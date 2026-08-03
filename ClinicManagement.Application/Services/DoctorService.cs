using AutoMapper;
using ClinicManagement.Application.Contracts;
using ClinicManagement.Application.DTOs;
using ClinicManagement.Domain.Constants;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.IRepository;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Application.Services
{
    public class DoctorService : IDoctorService
    {
        private readonly IDoctorRepository _doctorRepository;
        private readonly IMapper _mapper;
        private readonly ILogger<DoctorService> _logger;
        private readonly IApplicationUserManager _appUserManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly IGenericRepository<Specialization> _specializationRepo;

        public DoctorService(
            IDoctorRepository doctorRepository,
            IMapper mapper,
            ILogger<DoctorService> logger,
            IApplicationUserManager appUserManager,
            UserManager<ApplicationUser> userManager,
            IHttpContextAccessor httpContextAccessor,
            RoleManager<ApplicationRole> roleManager,
            IGenericRepository<Specialization> specializationRepo)
        {
            _doctorRepository = doctorRepository;
            _mapper = mapper;
            _logger = logger;
            _appUserManager = appUserManager;
            _userManager = userManager;
            _httpContextAccessor = httpContextAccessor;
            _roleManager = roleManager;
            _specializationRepo = specializationRepo;
        }

        public async Task<List<SelectListItem>> GetDoctorsAsSelectListAsync(ClaimsPrincipal user)
        {
            var doctors = await GetAllDoctorsAsync(user);

            return doctors.Select(d => new SelectListItem
            {
                Value = d.Id.ToString(),
                Text = $"Dr. {d.FirstName} {d.LastName} - {d.SpecializationName}",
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


        public async Task<DoctorDto> GetDoctorByIdAsync(Guid id, ClaimsPrincipal user)
        {
            try
            {
                _logger.LogInformation("Attempting to get doctor by ID: {DoctorId}", id);

                var doctor = await _doctorRepository.GetDoctorWithDetailsAsync(id);
                if (doctor == null)
                {
                    _logger.LogWarning("Doctor with ID {DoctorId} not found", id);
                    throw new KeyNotFoundException($"Doctor with ID {id} not found");
                }

                // Patients can view any doctor, but doctors can only view their own profile unless Admin
                var currentUserRole = await GetCurrentUserRoleAsync(user);
                if (currentUserRole == Roles.Doctor)
                {
                    var currentUserId = await  GetCurrentUserIdAsync(user); 
                    if (doctor.UserId != currentUserId)
                    {
                        _logger.LogWarning("Doctor {CurrentUserId} attempted to access another doctor {DoctorId} data", currentUserId, id);
                        throw new UnauthorizedAccessException(ExceptionMessages.DoctorViewOwn);
                    }
                }

                _logger.LogInformation("Successfully retrieved doctor with ID: {DoctorId}", id);
                return _mapper.Map<DoctorDto>(doctor);
            }
            catch (Exception ex) when (ex is KeyNotFoundException || ex is UnauthorizedAccessException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while getting doctor by ID: {DoctorId}", id);
                throw new ApplicationException(ExceptionMessages.ErrorRetrievingDoctor);
            }
        }

        public async Task<DoctorDto> GetCurrentDoctorAsync(ClaimsPrincipal user)
        {
            try
            {
                var currentUserId =   await GetCurrentUserIdAsync(user);
                var currentUserRole = await GetCurrentUserRoleAsync(user);

                if (currentUserRole != Roles.Doctor)
                {
                    _logger.LogWarning("User with role {UserRole} attempted to access doctor profile", currentUserRole);
                    throw new UnauthorizedAccessException(ExceptionMessages.DoctorOnlyAccess);
                }

                _logger.LogInformation("Getting current doctor for user ID: {UserId}", currentUserId);

                var doctor = await _doctorRepository.GetByUserIdAsync(currentUserId);
                if (doctor == null)
                {
                    _logger.LogWarning("Doctor profile not found for user ID: {UserId}", currentUserId);
                    throw new KeyNotFoundException(ExceptionMessages.DoctorProfileNotFound);
                }

                var doctorDto = _mapper.Map<DoctorDto>(doctor);
                _logger.LogInformation("Successfully retrieved current doctor data for user ID: {UserId}", currentUserId);

                return doctorDto;
            }
            catch (Exception ex) when (ex is KeyNotFoundException || ex is UnauthorizedAccessException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while getting current doctor data for user ID: {UserId}", GetCurrentUserIdAsync(user));
                throw new ApplicationException(ExceptionMessages.ErrorRetrievingYourDoctorData);
            }
        }

        public async Task<IEnumerable<DoctorDto>> GetAllDoctorsAsync(ClaimsPrincipal user)
        {
            try
            {
                _logger.LogInformation("Getting all doctors - requested by user with role: {UserRole}", await GetCurrentUserRoleAsync(user));

                var doctors = await _doctorRepository.GetDoctorsWithUserInfoAsync();
                var doctorDtos = _mapper.Map<IEnumerable<DoctorDto>>(doctors);

                _logger.LogInformation("Successfully retrieved {Count} doctors", doctorDtos.Count());
                return doctorDtos;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while getting all doctors: {Message}", ex.Message);
                throw new ApplicationException($"An error occurred while retrieving doctors data: {ex.Message}", ex);
            }
        }
        public async Task<DoctorDto> CreateDoctorAsync(CreateDoctorDto createDoctorDto, ClaimsPrincipal user)
        {
            try
            {
                
                var currentUserRole = await GetCurrentUserRoleAsync(user);
                if (currentUserRole != Roles.Admin)
                {
                    _logger.LogWarning("User with role {UserRole} attempted to create doctor profile", currentUserRole);
                    throw new UnauthorizedAccessException(ExceptionMessages.AdminCreateDoctor);
                }

                _logger.LogInformation("Creating doctor profile for email: {Email}", createDoctorDto.Email);

                
                var existingUser = await _userManager.FindByEmailAsync(createDoctorDto.Email); 
                if (existingUser != null)
                {
                    
                    var existingDoctor = await _doctorRepository.GetByUserIdAsync(existingUser.Id);
                    if (existingDoctor != null)
                    {
                        _logger.LogWarning("Doctor profile already exists for email: {Email}", createDoctorDto.Email);
                        throw new InvalidOperationException($"Doctor profile already exists for this email");
                    }

                    
                    throw new InvalidOperationException($"User with email {createDoctorDto.Email} already exists");
                }

                
                var newUser = new ApplicationUser
                {
                    Id = Guid.NewGuid(),
                    UserName = createDoctorDto.Email,
                    Email = createDoctorDto.Email,
                    PhoneNumber = createDoctorDto.OfficePhone,
                    firstname = ExtractFirstName(createDoctorDto.Name),
                    lastname = ExtractLastName(createDoctorDto.Name),
                    Gender = "Not Specified",
                    NationalId = GenerateDoctorNationalId(),
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    IsActive = true
                };

                
                var createUserResult = await _userManager.CreateAsync(newUser, createDoctorDto.Password); 
                if (!createUserResult.Succeeded)
                {
                    var errors = string.Join(", ", createUserResult.Errors.Select(e => e.Description));
                    _logger.LogError("Failed to create user: {Errors}", errors);
                    throw new ApplicationException($"Failed to create user account: {errors}");
                }

                if (!await _roleManager.RoleExistsAsync(Roles.Doctor))
                {
                    await _roleManager.CreateAsync(new ApplicationRole
                    {
                        Name = Roles.Doctor,
                        Description = "Medical doctor role",
                        IsActive = true
                    });
                }

                await _userManager.AddToRoleAsync(newUser, Roles.Doctor); 
                _logger.LogInformation("User created successfully with ID: {UserId}", newUser.Id);

                var doctor = new Doctor
                {
                    Name = createDoctorDto.Name,
                    SpecializationId = createDoctorDto.SpecializationId,
                    LicenseNumber = createDoctorDto.LicenseNumber,
                    Qualifications = createDoctorDto.Qualifications,
                    YearsOfExperience = createDoctorDto.YearsOfExperience,
                    Bio = createDoctorDto.Bio ?? string.Empty,
                    OfficePhone = createDoctorDto.OfficePhone,
                    OfficeAddress = createDoctorDto.OfficeAddress,
                    StartTime = TimeSpan.TryParse(createDoctorDto.StartTime, out TimeSpan startTime)
                        ? startTime
                        : new TimeSpan(9, 0, 0),
                    EndTime = TimeSpan.TryParse(createDoctorDto.EndTime, out TimeSpan endTime)
                        ? endTime
                        : new TimeSpan(17, 0, 0),
                    WorkingDays = createDoctorDto.WorkingDays,
                    ConsultationFee = createDoctorDto.ConsultationFee,
                    IsAvailable = createDoctorDto.IsAvailable,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    UserId = newUser.Id
                };

                await _doctorRepository.AddAsync(doctor);
                await _doctorRepository.SaveChangesAsync();

                _logger.LogInformation("Doctor created successfully with ID: {DoctorId} for user ID: {UserId}",
                    doctor.Id, newUser.Id);

                return await GetDoctorByIdAsync(doctor.Id, user);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is UnauthorizedAccessException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while creating doctor profile for email: {Email}", createDoctorDto.Email);
                throw new ApplicationException(ExceptionMessages.ErrorCreatingDoctor);
            }
        }

        private string ExtractFirstName(string fullName)
        {
            return fullName.Split(' ')[0];
        }

        private string ExtractLastName(string fullName)
        {
            var parts = fullName.Split(' ');
            return parts.Length > 1 ? string.Join(" ", parts.Skip(1)) : string.Empty;
        }

        private string GenerateDoctorNationalId()
        {
            return $"DOC-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString().Substring(0, 8).ToUpper()}";
        }
        
        public async Task<bool> UpdateDoctorAsync(Guid id, DoctorDto updateDoctorDto, ClaimsPrincipal user)
        {
            try
            {
                _logger.LogInformation("Updating doctor with ID: {DoctorId}", id);

                var doctor = await _doctorRepository.GetByIdAsync(id);
                if (doctor == null)
                {
                    _logger.LogWarning("Doctor with ID {DoctorId} not found for update", id);
                    throw new KeyNotFoundException($"Doctor with ID {id} not found");
                }

                var currentUserId =   await GetCurrentUserIdAsync(user);
                var currentUserRole = await GetCurrentUserRoleAsync(user);

                if (currentUserRole == Roles.Doctor && doctor.UserId != currentUserId)
                {
                    _logger.LogWarning("Doctor {CurrentUserId} attempted to update another doctor {DoctorId} data", currentUserId, id);
                    throw new UnauthorizedAccessException(ExceptionMessages.DoctorUpdateOwn);
                }

                _mapper.Map(updateDoctorDto, doctor);
                doctor.UpdatedAt = DateTime.UtcNow;

                _doctorRepository.Update(doctor);
                await _doctorRepository.SaveChangesAsync();

                _logger.LogInformation("Doctor with ID {DoctorId} updated successfully", id);
                return true;
            }
            catch (Exception ex) when (ex is KeyNotFoundException || ex is UnauthorizedAccessException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while updating doctor with ID: {DoctorId}", id);
                throw new ApplicationException(ExceptionMessages.ErrorUpdatingDoctor);
            }
        }

        public async Task DeleteDoctorAsync(Guid id, ClaimsPrincipal user)
        {
            try
            {
                _logger.LogInformation("Deleting doctor with ID: {DoctorId}", id);

                var doctor = await _doctorRepository.GetByIdAsync(id);
                if (doctor == null)
                {
                    _logger.LogWarning("Doctor with ID {DoctorId} not found for deletion", id);
                    throw new KeyNotFoundException($"Doctor with ID {id} not found");
                }
             
                var currentUserRole = await GetCurrentUserRoleAsync(user);
                if (currentUserRole != Roles.Admin)
                {
                    _logger.LogWarning("User with role {UserRole} attempted to delete doctor {DoctorId}", currentUserRole, id);
                    throw new UnauthorizedAccessException(ExceptionMessages.AdminDeleteDoctor);
                }

                _doctorRepository.Remove(doctor);
                await _doctorRepository.SaveChangesAsync();

                _logger.LogInformation("Doctor with ID {DoctorId} deleted successfully", id);
            }
            catch (Exception ex) when (ex is KeyNotFoundException || ex is UnauthorizedAccessException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while deleting doctor with ID: {DoctorId}", id);
                throw new ApplicationException(ExceptionMessages.ErrorDeletingDoctor);
            }
        }

        public async Task<IEnumerable<DoctorDto>> GetDoctorsBySpecialtyAsync(string specializationName, ClaimsPrincipal user)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(specializationName))
                {
                    _logger.LogWarning("Empty specialization provided for doctor search");
                    throw new ArgumentException(ExceptionMessages.SpecializationEmpty);
                }

                _logger.LogInformation("Searching doctors by specialization: {Specialization}", specializationName);

                var doctors = await _doctorRepository.GetDoctorsBySpecialtyAsync(specializationName.Trim());
                var doctorDtos = _mapper.Map<IEnumerable<DoctorDto>>(doctors);

                _logger.LogInformation("Found {Count} doctors for specialization: {Specialization}", doctorDtos.Count(), specializationName);
                return doctorDtos;
            }
            catch (Exception ex) when (ex is ArgumentException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while searching doctors by specialization: {Specialization}", specializationName);
                throw new ApplicationException(ExceptionMessages.ErrorSearchingDoctors);
            }
        }

        public async Task<IEnumerable<DoctorDto>> GetAvailableDoctorsAsync(DateTime date, TimeSpan time)
        {
            try
            {
                _logger.LogInformation("Getting available doctors for date: {Date} and time: {Time}", date.ToShortDateString(), time);

                if (date < DateTime.Today)
                {
                    _logger.LogWarning("Invalid date provided for available doctors: {Date}", date);
                    throw new ArgumentException(ExceptionMessages.CannotSearchPast);
                }

                var doctors = await _doctorRepository.GetAvailableDoctorsAsync(date, time);
                var doctorDtos = _mapper.Map<IEnumerable<DoctorDto>>(doctors);

                _logger.LogInformation("Found {Count} available doctors for {Date} at {Time}",
                    doctorDtos.Count(), date.ToShortDateString(), time);

                return doctorDtos;
            }
            catch (Exception ex) when (ex is ArgumentException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while getting available doctors for date: {Date} and time: {Time}",
                    date, time);
                throw new ApplicationException(ExceptionMessages.ErrorRetrievingAvailableDoctors);
            }
        }

        public async Task<int> GetDoctorsCountAsync(ClaimsPrincipal user)
        {
            try
            {
                var currentUserRole = await GetCurrentUserRoleAsync(user);
                if (currentUserRole != Roles.Admin)
                {
                    throw new UnauthorizedAccessException(ExceptionMessages.AdminViewCount);
                }

                var count = await _doctorRepository.CountAsync();
                _logger.LogInformation("Retrieved total doctors count: {Count}", count);

                return count;
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while getting doctors count");
                throw new ApplicationException(ExceptionMessages.ErrorRetrievingDoctorCount);
            }
        }

        public async Task<DoctorDto> CreateMyProfileAsync(CreateDoctorDto dto, ClaimsPrincipal user)
        {
            try
            {
                var userId = await GetCurrentUserIdAsync(user);

                var existing = await _doctorRepository.GetByUserIdAsync(userId);
                if (existing != null)
                {
                    _logger.LogWarning("Doctor profile already exists for user ID: {UserId}", userId);
                    throw new InvalidOperationException("You already have a doctor profile.");
                }

                if (!await _roleManager.RoleExistsAsync(Roles.Doctor))
                {
                    await _roleManager.CreateAsync(new ApplicationRole
                    {
                        Name = Roles.Doctor,
                        Description = "Medical doctor role",
                        IsActive = true
                    });
                }

                var appUser = await _userManager.FindByIdAsync(userId.ToString());
                if (appUser != null && !await _userManager.IsInRoleAsync(appUser, Roles.Doctor))
                {
                    await _userManager.AddToRoleAsync(appUser, Roles.Doctor);
                }

                var doctor = new Doctor
                {
                    Name = dto.Name,
                    SpecializationId = dto.SpecializationId,
                    LicenseNumber = dto.LicenseNumber,
                    Qualifications = dto.Qualifications,
                    YearsOfExperience = dto.YearsOfExperience,
                    Bio = dto.Bio ?? string.Empty,
                    OfficePhone = dto.OfficePhone,
                    OfficeAddress = dto.OfficeAddress,
                    StartTime = TimeSpan.TryParse(dto.StartTime, out var startTime)
                        ? startTime
                        : new TimeSpan(9, 0, 0),
                    EndTime = TimeSpan.TryParse(dto.EndTime, out var endTime)
                        ? endTime
                        : new TimeSpan(17, 0, 0),
                    WorkingDays = dto.WorkingDays,
                    ConsultationFee = dto.ConsultationFee,
                    IsAvailable = dto.IsAvailable,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    UserId = userId
                };

                await _doctorRepository.AddAsync(doctor);
                await _doctorRepository.SaveChangesAsync();

                _logger.LogInformation("Doctor profile created via self-service for user ID: {UserId}", userId);

                return await GetDoctorByIdAsync(doctor.Id, user);
            }
            catch (InvalidOperationException)
            {
                throw;
            }
            catch (UnauthorizedAccessException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating doctor profile via self-service");
                throw new ApplicationException("An error occurred while creating your doctor profile.");
            }
        }

        public async Task<IEnumerable<SelectListItem>> GetSpecializationsSelectListAsync()
        {
            var specializations = await _specializationRepo.GetAllAsync();
            return specializations.Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = s.Name
            });
        }
    }
}
