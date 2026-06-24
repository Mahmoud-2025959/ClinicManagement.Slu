using AutoMapper;
using ClinicManagement.Application.Contracts;
using ClinicManagement.Application.DTOs;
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

        public DoctorService(
            IDoctorRepository doctorRepository,
            IMapper mapper,
            ILogger<DoctorService> logger,
            IApplicationUserManager appUserManager,   
            UserManager<ApplicationUser> userManager, 
            IHttpContextAccessor httpContextAccessor,
            RoleManager<ApplicationRole> roleManager)
        {
            _doctorRepository = doctorRepository;
            _mapper = mapper;
            _logger = logger;
            _appUserManager = appUserManager; 
            _userManager = userManager;       
            _httpContextAccessor = httpContextAccessor;
            _roleManager = roleManager;
        }

        public async Task<List<SelectListItem>> GetDoctorsAsSelectListAsync(ClaimsPrincipal user)
        {
            var doctors = await GetAllDoctorsAsync(user);

            return doctors.Select(d => new SelectListItem
            {
                Value = d.Id.ToString(),
                Text = $"Dr. {d.FirstName} {d.LastName} - {d.Specialty}",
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
                if (currentUserRole == "Doctor")
                {
                    var currentUserId = await  GetCurrentUserIdAsync(user); 
                    if (doctor.UserId != currentUserId)
                    {
                        _logger.LogWarning("Doctor {CurrentUserId} attempted to access another doctor {DoctorId} data", currentUserId, id);
                        throw new UnauthorizedAccessException("You can only view your own doctor profile");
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
                throw new ApplicationException("An error occurred while retrieving doctor data");
            }
        }

        public async Task<DoctorDto> GetCurrentDoctorAsync(ClaimsPrincipal user)
        {
            try
            {
                var currentUserId =   await GetCurrentUserIdAsync(user);
                var currentUserRole = await GetCurrentUserRoleAsync(user);

                if (currentUserRole != "Doctor")
                {
                    _logger.LogWarning("User with role {UserRole} attempted to access doctor profile", currentUserRole);
                    throw new UnauthorizedAccessException("Only doctors can access doctor profile");
                }

                _logger.LogInformation("Getting current doctor for user ID: {UserId}", currentUserId);

                var doctor = await _doctorRepository.GetByUserIdAsync(currentUserId);
                if (doctor == null)
                {
                    _logger.LogWarning("Doctor profile not found for user ID: {UserId}", currentUserId);
                    throw new KeyNotFoundException("Doctor profile not found");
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
                throw new ApplicationException("An error occurred while retrieving your doctor data");
            }
        }

        public async Task<IEnumerable<DoctorDto>> GetAllDoctorsAsync(ClaimsPrincipal user)
        {
            try
            {
                _logger.LogInformation("Getting all doctors - requested by user with role: {UserRole}", GetCurrentUserRoleAsync(user));

                var doctors = await _doctorRepository.GetDoctorsWithUserInfoAsync();
                var doctorDtos = _mapper.Map<IEnumerable<DoctorDto>>(doctors);

                _logger.LogInformation("Successfully retrieved {Count} doctors", doctorDtos.Count());
                return doctorDtos;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while getting all doctors");
                throw new ApplicationException("An error occurred while retrieving doctors data");
            }
        }
        public async Task<DoctorDto> CreateDoctorAsync(CreateDoctorDto createDoctorDto, ClaimsPrincipal user)
        {
            try
            {
                // 1. تحقق إذا اليوزر الحالي هو Admin
                var currentUserRole = await GetCurrentUserRoleAsync(user);
                if (currentUserRole != "Admin")
                {
                    _logger.LogWarning("User with role {UserRole} attempted to create doctor profile", currentUserRole);
                    throw new UnauthorizedAccessException("Only administrators can create doctor profiles");
                }

                _logger.LogInformation("Creating doctor profile for email: {Email}", createDoctorDto.Email);

                // 2. تحقق إذا الإيميل موجود بالفعل
                var existingUser = await _userManager.FindByEmailAsync(createDoctorDto.Email); // ✅ استخدم _userManager
                if (existingUser != null)
                {
                    // تحقق إذا اليوزر ده عنده doctor profile بالفعل
                    var existingDoctor = await _doctorRepository.GetByUserIdAsync(existingUser.Id);
                    if (existingDoctor != null)
                    {
                        _logger.LogWarning("Doctor profile already exists for email: {Email}", createDoctorDto.Email);
                        throw new InvalidOperationException($"Doctor profile already exists for this email");
                    }

                    // لو اليوزر موجود لكن مش دكتور
                    throw new InvalidOperationException($"User with email {createDoctorDto.Email} already exists");
                }

                // 3. إنشاء ApplicationUser جديد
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

                // 4. حفظ اليوزر الجديد باستخدام UserManager
                var createUserResult = await _userManager.CreateAsync(newUser, createDoctorDto.Password); // ✅ استخدم _userManager
                if (!createUserResult.Succeeded)
                {
                    var errors = string.Join(", ", createUserResult.Errors.Select(e => e.Description));
                    _logger.LogError("Failed to create user: {Errors}", errors);
                    throw new ApplicationException($"Failed to create user account: {errors}");
                }

                // 5. إضافة الـ Role للـ User
                if (!await _roleManager.RoleExistsAsync("Doctor"))
                {
                    await _roleManager.CreateAsync(new ApplicationRole
                    {
                        Name = "Doctor",
                        Description = "Medical doctor role",
                        //CreatedAt = DateTime.UtcNow,
                        IsActive = true
                    });
                }

                await _userManager.AddToRoleAsync(newUser, "Doctor"); // ✅ استخدم _userManager
                _logger.LogInformation("User created successfully with ID: {UserId}", newUser.Id);

                // 6. الآن إنشاء Doctor باستخدام الـ UserId الجديد
                var doctor = new Doctor
                {
                    Name = createDoctorDto.Name,
                    Specialty = createDoctorDto.Specialty,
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

                    // ✅ هنا هنستخدم الـ UserId الجديد
                    UserId = newUser.Id
                };

                // 7. حفظ Doctor في قاعدة البيانات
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
                throw new ApplicationException("An error occurred while creating doctor profile");
            }
        }

        // Helper methods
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
        //public async Task<DoctorDto> CreateDoctorAsync(CreateDoctorDto createDoctorDto, ClaimsPrincipal user)
        //{
        //    try
        //    {
        //        // Only Admin can create doctor profiles
        //        var currentUserRole = await GetCurrentUserRoleAsync(user);
        //        if (currentUserRole != "Admin")
        //        {
        //            _logger.LogWarning("User with role {UserRole} attempted to create doctor profile", currentUserRole);
        //            throw new UnauthorizedAccessException("Only administrators can create doctor profiles");
        //        }

        //        _logger.LogInformation("Creating doctor profile for user ID: {UserId}", createDoctorDto.UserId);

        //        var existingDoctor = await _doctorRepository.GetByUserIdAsync(createDoctorDto.UserId);
        //        if (existingDoctor != null)
        //        {
        //            _logger.LogWarning("Doctor profile already exists for user ID: {UserId}", createDoctorDto.us);
        //            throw new InvalidOperationException($"Doctor profile already exists for this user");
        //        }

        //        var doctor = _mapper.Map<Doctor>(createDoctorDto);
        //        await _doctorRepository.AddAsync(doctor);
        //        await _doctorRepository.SaveChangesAsync();

        //        _logger.LogInformation("Doctor profile created successfully with ID: {DoctorId} for user ID: {UserId}",
        //            doctor.Id, createDoctorDto.UserId);

        //        return await GetDoctorByIdAsync(doctor.Id,user);
        //    }
        //    catch (Exception ex) when (ex is InvalidOperationException || ex is UnauthorizedAccessException)
        //    {
        //        throw;
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error occurred while creating doctor profile for user ID: {UserId}", createDoctorDto.UserId);
        //        throw new ApplicationException("An error occurred while creating doctor profile");
        //    }
        //}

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

                // Check authorization - Doctors can update their own profile, Admin can update any
                var currentUserId =   await GetCurrentUserIdAsync(user);
                var currentUserRole = await GetCurrentUserRoleAsync(user);

                if (currentUserRole == "Doctor" && doctor.UserId != currentUserId)
                {
                    _logger.LogWarning("Doctor {CurrentUserId} attempted to update another doctor {DoctorId} data", currentUserId, id);
                    throw new UnauthorizedAccessException("You can only update your own doctor profile");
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
                throw new ApplicationException("An error occurred while updating doctor profile");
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
                if (currentUserRole != "Admin")
                {
                    _logger.LogWarning("User with role {UserRole} attempted to delete doctor {DoctorId}", currentUserRole, id);
                    throw new UnauthorizedAccessException("Only administrators can delete doctor profiles");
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
                throw new ApplicationException("An error occurred while deleting doctor profile");
            }
        }

        public async Task<IEnumerable<DoctorDto>> GetDoctorsBySpecialtyAsync(string specialty, ClaimsPrincipal user)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(specialty))
                {
                    _logger.LogWarning("Empty specialty provided for doctor search");
                    throw new ArgumentException("Specialty cannot be empty");
                }

                _logger.LogInformation("Searching doctors by specialty: {Specialty}", specialty);

                var doctors = await _doctorRepository.GetDoctorsBySpecialtyAsync(specialty.Trim());
                var doctorDtos = _mapper.Map<IEnumerable<DoctorDto>>(doctors);

                _logger.LogInformation("Found {Count} doctors for specialty: {Specialty}", doctorDtos.Count(), specialty);
                return doctorDtos;
            }
            catch (Exception ex) when (ex is ArgumentException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while searching doctors by specialty: {Specialty}", specialty);
                throw new ApplicationException("An error occurred while searching doctors by specialty");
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
                    throw new ArgumentException("Cannot search for available doctors in the past");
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
                throw new ApplicationException("An error occurred while retrieving available doctors");
            }
        }

        public async Task<int> GetDoctorsCountAsync(ClaimsPrincipal user)
        {
            try
            {
                // Only Admin can view total count
                var currentUserRole = await GetCurrentUserRoleAsync(user);
                if (currentUserRole != "Admin")
                {
                    throw new UnauthorizedAccessException("Only administrators can view total doctors count");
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
                throw new ApplicationException("An error occurred while retrieving doctors count");
            }
        }

        //public async Task<IEnumerable<DoctorDto>> getDoctorsByyearsofex(int Experience,ClaimsPrincipal user)
        //{
        //    var userid = await GetCurrentUserIdAsync(user);

        //}
    }
}
