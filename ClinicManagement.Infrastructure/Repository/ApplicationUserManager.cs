using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.IRepository;
using ClinicManagement.Infrastructure.Extentions;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Infrastructure.Repository
{
    public class ApplicationUserManager : IApplicationUserManager
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<ApplicationRole> _roleManager;

        public ApplicationUserManager(UserManager<ApplicationUser> userManager, RoleManager<ApplicationRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        public async Task<IdentityResponse> RegisterUserAsync(ApplicationUser user, string Password)
        {
            if (user.Email != null && await _userManager.FindByEmailAsync(user.Email) != null)
            {
                return IdentityResponse.Fail("Email already exists! Please try a different one!");
            }
            user.UserName ??= user.Email;
            if (user.UserName != null && await _userManager.FindByNameAsync(user.UserName) != null)
            {
                return IdentityResponse.Fail("User Name already exists! Please try a different one");
            }
            var rs = await _userManager.CreateAsync(user, Password);
            return rs.ToIdentityResponse();
        }

        public async Task<ApplicationUser> FindByEmailAsync(string email)
        {
            return await _userManager.FindByEmailAsync(email);
        }
        public async Task<bool> IsUserLockedOutAsync(string email)
        {
            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                return false; // User not found, no lockout
            }

            // Check if the user is locked out
            return await _userManager.IsLockedOutAsync(user);
        }
        public async Task<ApplicationUser> GetUserByNameAsync(string userName)
        {
            return await _userManager.FindByNameAsync(userName);
        }

        public async Task<ApplicationUser> GetUserByEmailAsync(string userName)
        {
            return await _userManager.FindByEmailAsync(userName);
        }

        public async Task<ApplicationUser> GetUserByIdAsync(string userId)
        {
            return await _userManager.FindByIdAsync(userId);
        }

        public async Task<IList<string>> GetRolesAsync(ApplicationUser user)
        {
            return await _userManager.GetRolesAsync(user);
        }
        public async Task<IEnumerable<string>> GetRoleIdsAsync(ApplicationUser user)
        {
            // Get the roles associated with the user
            var roles = await _userManager.GetRolesAsync(user);

            // Get the role IDs for each role
            var roleIds = new List<string>();
            foreach (var roleName in roles)
            {
                var role = await _roleManager.FindByNameAsync(roleName);
                if (role != null)
                {
                    roleIds.Add(role.Id.ToString());
                }
            }

            return roleIds;
        }

        public async Task<IList<Claim>> GetClaimsAsync(ApplicationUser user)
        {
            return await _userManager.GetClaimsAsync(user);
        }

        public async Task<ApplicationUser> GetUserAsync(ClaimsPrincipal claimsPrincipal)
        {
            return await _userManager.GetUserAsync(claimsPrincipal);
        }

        public async Task<IdentityResponse> AddToRoleAsync(ApplicationUser user, string roleName)
        {
            var rs = await _userManager.AddToRoleAsync(user, roleName);
            return rs.ToIdentityResponse();


        }


        public async Task<IdentityResponse> AddToRolesAsync(ApplicationUser user, List<string> roleNames)
        {
            var rs = await _userManager.AddToRolesAsync(user, roleNames);
            return rs.ToIdentityResponse();
        }

        public async Task<IdentityResponse> RemoveFromRoleAsync(ApplicationUser user, string roleName)
        {


            var rs = await _userManager.RemoveFromRoleAsync(user, roleName);
            return rs.ToIdentityResponse();
        }

        public async Task<IdentityResponse> RemoveFromRolesAsync(ApplicationUser user, List<string> roleNames)
        {

            var rs = await _userManager.RemoveFromRolesAsync(user, roleNames);
            return rs.ToIdentityResponse();
        }

        public async Task<IdentityResponse> AddClaimsAsync(ApplicationUser user, List<Claim> claims)
        {
            var rs = await _userManager.AddClaimsAsync(user, claims);
            return rs.ToIdentityResponse();
        }

        public async Task<IdentityResponse> AddClaimAsync(ApplicationUser user, Claim claim)
        {
            var rs = await _userManager.AddClaimAsync(user, claim);
            return rs.ToIdentityResponse();
        }

        public async Task<IdentityResponse> RemoveClaimsAsync(ApplicationUser user, List<Claim> claims)
        {
            var rs = await _userManager.RemoveClaimsAsync(user, claims);
            return rs.ToIdentityResponse();
        }

        public async Task<IdentityResponse> UpdateAsync(ApplicationUser user)
        {
            var rs = await _userManager.UpdateAsync(user);
            return rs.ToIdentityResponse();
        }

        public async Task<IdentityResponse> HasClaimAsync(ApplicationUser user, Claim claim)
        {
            var claims = await _userManager.GetClaimsAsync(user);
            return claims.Any(x => x.Type == claim.Type && x.Value == claim.Value)
                ? IdentityResponse.Success("Claim Exists")
                : IdentityResponse.Fail("Claim does not exist");
        }

        public IQueryable<ApplicationUser> Users()
        {
            return _userManager.Users;
        }

        public async Task<IdentityResponse> CheckPasswordAsync(ApplicationUser user, string password)
        {
            var rs = await _userManager.CheckPasswordAsync(user, password);
            return rs ? IdentityResponse.Success("Password is correct") : IdentityResponse.Fail("Password is not correct");
        }


        public async Task<IdentityResponse> ChangePasswordAsync(ApplicationUser user, string currentPassword, string newPassword)
        {
            var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);

            return result.Succeeded
                ? IdentityResponse.Success("Password changed successfully")
                : IdentityResponse.Fail("Failed to change password", (List<string>)result.Errors.Select(e => e.Description));
        }
        public async Task<IdentityResponse> ConfirmPasswordResetAsync(string userEmail, string newPassword)
        {
            var user = await _userManager.FindByEmailAsync(userEmail);

            if (user == null)
            {
                IdentityResponse.Fail("User not Found");
            }
            // Generate a password reset token
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);

            // Reset the user's password
            var result = await _userManager.ResetPasswordAsync(user, token, newPassword);

            return result.Succeeded
              ? IdentityResponse.Success("Password changed successfully")
              : IdentityResponse.Fail("Failed to change password", (List<string>)result.Errors.Select(e => e.Description));
        }
    }
}
