using ClinicManagement.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Domain.IRepository
{
    public interface IApplicationUserManager
    {
        Task<IdentityResponse> RegisterUserAsync(ApplicationUser user, string password);
        Task<ApplicationUser> FindByEmailAsync(string email);
        Task<ApplicationUser> GetUserByNameAsync(string userName);
        Task<bool> IsUserLockedOutAsync(string email);
        Task<ApplicationUser> GetUserByEmailAsync(string Email);
        Task<ApplicationUser> GetUserByIdAsync(string userId);
        Task<IList<string>> GetRolesAsync(ApplicationUser user);
        Task<IEnumerable<string>> GetRoleIdsAsync(ApplicationUser user);

        Task<IList<Claim>> GetClaimsAsync(ApplicationUser user);
        Task<ApplicationUser> GetUserAsync(ClaimsPrincipal claimsPrincipal);
        Task<IdentityResponse> AddToRoleAsync(ApplicationUser user, string roleName);
        Task<IdentityResponse> AddToRolesAsync(ApplicationUser user, List<string> roleNames);
        Task<IdentityResponse> RemoveFromRoleAsync(ApplicationUser user, string roleName);
        Task<IdentityResponse> RemoveFromRolesAsync(ApplicationUser user, List<string> roleNames);
        Task<IdentityResponse> AddClaimsAsync(ApplicationUser user, List<Claim> claims);
        Task<IdentityResponse> AddClaimAsync(ApplicationUser user, Claim claim);
        Task<IdentityResponse> RemoveClaimsAsync(ApplicationUser user, List<Claim> claims);
        Task<IdentityResponse> UpdateAsync(ApplicationUser user);
        Task<IdentityResponse> HasClaimAsync(ApplicationUser user, Claim claim);
        Task<IdentityResponse> CheckPasswordAsync(ApplicationUser user, string password);
        Task<IdentityResponse> ChangePasswordAsync(ApplicationUser user, string currentPassword, string newPassword);
        Task<IdentityResponse> ConfirmPasswordResetAsync(string userEmail, string newPassword);
        IQueryable<ApplicationUser> Users();
    }
}
