using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.IRepository;
using ClinicManagement.Infrastructure.DbContext;
using ClinicManagement.Infrastructure.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Infrastructure.Repository
{
    public class TokenService : ITokenService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly JwtOptions _jwtSettings;
        private readonly AppDbContext _context;

        public TokenService(UserManager<ApplicationUser> userManager,
             JwtOptions jwtOptions, AppDbContext context)
        {
            _userManager = userManager;
            _jwtSettings = jwtOptions;
            _context = context;
        }

        public async Task<string> GenerateAccessTokenAsync(ApplicationUser user)
        {
            Console.WriteLine($"JWT Settings: SigningKey = {_jwtSettings?.SigningKey}");
            Console.WriteLine($"JWT Settings: Issuer = {_jwtSettings?.Issuer}");
            Console.WriteLine($"JWT Settings: Audience = {_jwtSettings?.Audience}");
            Console.WriteLine($"JWT Settings: Duration = {_jwtSettings?.DurationInMinutes}"); 


            if (string.IsNullOrEmpty(_jwtSettings?.SigningKey))
            {
                throw new InvalidOperationException
                (
                    $"JWT SigningKey is null or empty. " +
                    $"Issuer: {_jwtSettings?.Issuer}, " +
                    $"Audience: {_jwtSettings?.Audience}, " +
                    $"Duration: {_jwtSettings?.DurationInMinutes}"
                );
            }



            var Roles = await _userManager.GetRolesAsync(user);
            var Claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.UserName ?? string.Empty)
            };

            Claims.AddRange(Roles.Select(r => new Claim(ClaimTypes.Role, r)));


            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SigningKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _jwtSettings.Issuer ?? "ClinicManagement",
                audience: _jwtSettings.Audience ?? "ClinicManagement-Users",
                claims: Claims,
                expires: DateTime.UtcNow.AddMinutes(_jwtSettings.DurationInMinutes > 0 ? _jwtSettings.DurationInMinutes : 60),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);


        }
        public async Task<RefreshToken> GenerateRefreshTokenAsync(ApplicationUser user)
        {
            var token = new RefreshToken
            {
                Token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)),
                UserId = user.Id,
                ExpiryDate = DateTime.UtcNow.AddMinutes(_jwtSettings.DurationInMinutes)
            };

            _context.RefreshTokens.Add(token);
            await _context.SaveChangesAsync();

            return token;
        }

        public async Task InvalidateRefreshTokenAsync(string token)
        {
            var existing = await _context.RefreshTokens.FirstOrDefaultAsync(t => t.Token == token);
            if (existing != null)
            {
                existing.IsRevoked = true;
                await _context.SaveChangesAsync();
            }
        }

        public async Task<RefreshToken?> GetValidRefreshTokenAsync(string token)
        {
            var existing = await _context.RefreshTokens
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.Token == token && !t.IsRevoked);

            if (existing == null || existing.ExpiryDate < DateTime.UtcNow)
                return null;

            return existing;
        }
    }
}
