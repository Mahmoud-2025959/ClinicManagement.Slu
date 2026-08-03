using ClinicManagement.Application.Contracts;
using ClinicManagement.Application.DTOs;
using ClinicManagement.Application.DTOs.AuthDtos;
using ClinicManagement.Domain.Constants;
using ClinicManagement.Domain.Entities;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Security.Claims;

namespace ClinicManagement.Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly IAccountService _accountService;
        private readonly ILogger<AccountController> _logger;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IDoctorService _doctorService;
        private readonly IPatientService _patientService;
        public AccountController(IAccountService accountService, ILogger<AccountController> logger,
             UserManager<ApplicationUser> userManager,
                        SignInManager<ApplicationUser> signInManager,
                        IDoctorService doctorService,
                        IPatientService patientService)
        {
            _accountService = accountService;
            _logger = logger;
            _userManager = userManager;
            _signInManager = signInManager;
            _doctorService = doctorService;
            _patientService = patientService;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterRequest model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var result = await _accountService.RegisterAsync(model);

                if (!result.Success)
                {
                    ModelState.AddModelError("", result.Message);
                    return View(model);
                }

                var user = await _userManager.FindByEmailAsync(model.Email);
                if (user != null)
                {
                    await _signInManager.SignInAsync(user, isPersistent: true);

                    _logger.LogInformation("User registered and signed in successfully: {Email} with role: {Role}",
                        model.Email, result.Role);

                    return RedirectToAction("Index", "Home");
                }
                else
                {
                    ModelState.AddModelError("", "User creation failed");
                    return View(model);
                }
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginDto model, string returnUrl = null)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var result = await _accountService.LoginAsync(model);
                if (result == null)
                {
                    ModelState.AddModelError("", AuthMessages.InvalidCredentials);
                    return View(model);
                }

                
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, result.ID.ToString()),
                    new Claim(ClaimTypes.Email, model.Email),
                    new Claim(ClaimTypes.Role, result.Role),
                    new Claim(ClaimTypes.Name, model.Email)
                };

                var claimsIdentity = new ClaimsIdentity(claims, IdentityConstants.ApplicationScheme);
                var claimsPrincipal = new ClaimsPrincipal(claimsIdentity);

                await HttpContext.SignInAsync(IdentityConstants.ApplicationScheme, claimsPrincipal,
                    new AuthenticationProperties
                    {
                        IsPersistent = true,
                        ExpiresUtc = DateTime.UtcNow.AddHours(1)
                    });

                Response.Cookies.Append("AccessToken", result.AccessToken, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Strict,
                    Expires = DateTimeOffset.UtcNow.AddHours(1)
                });

                Response.Cookies.Append("RefreshToken", result.RefreshToken, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Strict,
                    Expires = DateTimeOffset.UtcNow.AddDays(7)
                });

                _logger.LogInformation("User logged in successfully: {Email} with role: {Role}",
                    model.Email, result.Role);

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }

                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(userId))
                {
                    await _accountService.LogoutAsync(userId);
                }

                await HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);

                Response.Cookies.Delete("AccessToken");
                Response.Cookies.Delete("RefreshToken");

                _logger.LogInformation("User logged out successfully");
                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during logout");
                return RedirectToAction("Index", "Home");
            }
        }

        [HttpGet]
        [Authorize]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return RedirectToAction("Login");
                }

                await _accountService.ChangePasswordAsync(userId, model.CurrentPassword, model.NewPassword);

                ViewBag.SuccessMessage = AuthMessages.PasswordChanged;
                return View();
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userEmail = User.FindFirst(ClaimTypes.Email)?.Value;
            var userName = User.FindFirst(ClaimTypes.Name)?.Value;
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value ?? User.Claims
                .Where(c => c.Type == ClaimTypes.Role)
                .Select(c => c.Value)
                .FirstOrDefault() ?? "";

            ViewBag.UserId = userId;
            ViewBag.UserEmail = userEmail;
            ViewBag.UserName = userName;
            ViewBag.UserRole = userRole;

            if (Guid.TryParse(userId, out var userGuid))
            {
                var appUser = await _userManager.FindByIdAsync(userGuid.ToString());
                ViewBag.AppUser = appUser;
            }

            if (User.IsInRole(Roles.Doctor))
            {
                try
                {
                    ViewBag.DoctorProfile = await _doctorService.GetCurrentDoctorAsync(User);
                }
                catch (KeyNotFoundException)
                {
                    return RedirectToAction("CreateMyProfile", "Doctor");
                }
            }
            else if (User.IsInRole(Roles.Patient))
            {
                try
                {
                    ViewBag.PatientProfile = await _patientService.GetCurrentPatientAsync(User);
                }
                catch (KeyNotFoundException)
                {
                    return RedirectToAction("CreateProfile", "Patient");
                }
            }

            return View();
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        [Authorize]
        public IActionResult DebugClaims()
        {
            var claims = User.Claims.Select(c => new { c.Type, c.Value }).ToList();
            return Json(claims);
        }
    }

    public class ChangePasswordViewModel
    {
        public string CurrentPassword { get; set; }
        public string NewPassword { get; set; }
        public string ConfirmNewPassword { get; set; }
    }
}