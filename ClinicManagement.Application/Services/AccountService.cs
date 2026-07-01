using ClinicManagement.Application.Contracts;
using ClinicManagement.Application.DTOs;
using ClinicManagement.Application.DTOs.AuthDtos;
using ClinicManagement.Domain.Constants;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.IRepository;
using ClinicManagement.Infrastructure.DbContext;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace ClinicManagement.Application.Services
{
    public class AccountService : IAccountService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly ITokenService _tokenService;
        private readonly AppDbContext _context;
        private readonly ILogger<AccountService> _logger;
        private readonly IApplicationUserManager _manager;

        public AccountService(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<ApplicationRole> roleManager,
            ITokenService tokenService,
            AppDbContext context,
            ILogger<AccountService> logger,IApplicationUserManager manager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _tokenService = tokenService;
            _context = context;
            _logger = logger;
            _manager = manager;
        }

        public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
        {
            _logger.LogInformation("Starting registration for email: {Email}", request.Email);

            if (request.Password != request.ConfirmPassword)
                throw new ArgumentException(AuthMessages.PasswordsDoNotMatch);

            if (string.IsNullOrEmpty(request.Role))
                request.Role = Roles.Patient;

            var existingUser = await _userManager.FindByEmailAsync(request.Email);
            if (existingUser != null)
                throw new ApplicationException(ExceptionMessages.ErrorRegisteringUser);

            var user = new ApplicationUser
            {
                UserName = request.Email,
                Email = request.Email,
                firstname = request.FirstName,
                lastname = request.LastName,
                dateofbirth = request.DateOfBirth,
                address = request.Address,
                city = request.City,
                country = request.Country,
                PhoneNumber = request.PhoneNumber,
                Gender = request.Gender,
                NationalId = request.NationalId,
                SecurityStamp = Guid.NewGuid().ToString() 
            };

            var createResult = await _userManager.CreateAsync(user, request.Password);
            if (!createResult.Succeeded)
            {
                _logger.LogError("User registration failed: {Errors}",
                    string.Join(", ", createResult.Errors.Select(e => e.Description)));
                throw new ApplicationException(string.Join(", ", createResult.Errors.Select(e => e.Description)));
            }

            _logger.LogInformation("User created successfully with ID: {UserId}", user.Id);

            
            if (!await _roleManager.RoleExistsAsync(request.Role))
            {
                _logger.LogInformation("Creating role: {Role}", request.Role);
                var roleResult = await _roleManager.CreateAsync(new ApplicationRole
                {
                    Name = request.Role,
                    NormalizedName = request.Role.ToUpper()
                });

                if (!roleResult.Succeeded)
                {
                    _logger.LogWarning("Role creation had issues: {Errors}",
                        string.Join(", ", roleResult.Errors.Select(e => e.Description)));
                }
            }

            var addToRoleResult = await _userManager.AddToRoleAsync(user, request.Role);
            if (!addToRoleResult.Succeeded)
            {
                _logger.LogWarning("Role assignment failed but user created: {Errors}",
                    string.Join(", ", addToRoleResult.Errors.Select(e => e.Description)));
            }
            else
            {
                _logger.LogInformation("Role {Role} assigned to user {Email}", request.Role, request.Email);
            }

            return new AuthResponse
            {
                ID = user.Id, 
                Email = user.Email,
                Role = request.Role,
                FirstName = user.firstname,
                LastName = user.lastname,
                Success = true,
                Message = "Registration successful"
            };
        }

        public async Task<AuthResponse> LoginAsync(LoginDto request)
        {
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            {
                _logger.LogWarning("Login attempt with empty email or password");
                throw new UnauthorizedAccessException(ExceptionMessages.EmailPasswordRequired);
            }

            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
            {
                _logger.LogWarning("Login failed for non-existent user: {Email}", request.Email);
                throw new UnauthorizedAccessException(ExceptionMessages.InvalidCredentials);
            }

            var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, false);
            if (!result.Succeeded)
            {
                _logger.LogWarning("Login failed for user: {Email} - Invalid password", request.Email);
                throw new UnauthorizedAccessException(ExceptionMessages.InvalidCredentials);
            }

            var userRoles = await _userManager.GetRolesAsync(user);
            var primaryRole = userRoles.FirstOrDefault() ?? Roles.Patient;

            string accessToken;
            RefreshToken refreshToken;

            try
            {
                
                accessToken = await _tokenService.GenerateAccessTokenAsync(user);
                refreshToken = await _tokenService.GenerateRefreshTokenAsync(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Token generation failed for user: {Email}", request.Email);

                
                return new AuthResponse
                {
                    Success = true,
                    Message = "Login successful (without tokens)",
                    ID = user.Id,
                    Email = user.Email,
                    Role = primaryRole,
                    FirstName = user.firstname,
                    LastName = user.lastname
                };
            }

            _logger.LogInformation("User logged in successfully: {Email} with roles: {Roles}",
                request.Email, string.Join(", ", userRoles));

            return new AuthResponse
            {
                Success = true,
                Message = "Login successful",
                AccessToken = accessToken,
                RefreshToken = refreshToken?.Token,
                ExpiresIn = 3600,
                ID = user.Id,
                Email = user.Email,
                Role = primaryRole,
                FirstName = user.firstname,
                LastName = user.lastname
            };
        }

        public async Task LogoutAsync(string userId)
        {
            var tokens = _context.RefreshTokens
                .Where(t => t.UserId.ToString() == userId && !t.IsRevoked);

            foreach (var token in tokens)
                token.IsRevoked = true;

            await _context.SaveChangesAsync();
        }

        public async Task<AuthResponse> RefreshTokenAsync(string token, string deviceId,
            string deviceName, string ipAddress, string userAgent)
        {
            var existing = await _context.RefreshTokens
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.Token == token && !t.IsRevoked);

            if (existing == null || existing.ExpiryDate < DateTime.UtcNow)
                throw new UnauthorizedAccessException(ExceptionMessages.InvalidRefreshToken);

            existing.IsRevoked = true;

            var newAccess = await _tokenService.GenerateAccessTokenAsync(existing.User);
            var newRefresh = await _tokenService.GenerateRefreshTokenAsync(existing.User);

            newRefresh.DeviceId = deviceId;
            newRefresh.DeviceName = deviceName;
            newRefresh.IpAddress = ipAddress;
            newRefresh.UserAgent = userAgent;

            await _context.SaveChangesAsync();

            return new AuthResponse
            {
                AccessToken = newAccess,
                RefreshToken = newRefresh.Token
            };
        }

        public async Task ChangePasswordAsync(string userId, string currentPassword, string newPassword)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                throw new Exception(ExceptionMessages.UserNotFound);

            var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
            if (!result.Succeeded)
                throw new ApplicationException(string.Join(", ", result.Errors.Select(e => e.Description)));
        }
    }
}
