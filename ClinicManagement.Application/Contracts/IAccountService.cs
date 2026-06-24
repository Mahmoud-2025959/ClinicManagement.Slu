using ClinicManagement.Application.DTOs;
using ClinicManagement.Application.DTOs.AuthDtos;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Application.Contracts
{
    public interface IAccountService
    {
        Task<AuthResponse> LoginAsync(LoginDto request);
        Task<AuthResponse> RegisterAsync(RegisterRequest request);
        Task LogoutAsync(string userId);
        Task<AuthResponse> RefreshTokenAsync(string token, string deviceId, string deviceName, string ipAddress, string userAgent);
        Task ChangePasswordAsync(string userId, string currentPassword, string newPassword);
    }
}
