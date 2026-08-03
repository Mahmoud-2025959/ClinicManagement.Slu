using ClinicManagement.Application.DTOs;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Application.Contracts
{
    public interface IDoctorService
    {
        Task<List<SelectListItem>> GetDoctorsAsSelectListAsync(ClaimsPrincipal user);
        Task<DoctorDto> GetDoctorByIdAsync(Guid id, ClaimsPrincipal user);
        Task<DoctorDto> GetCurrentDoctorAsync(ClaimsPrincipal user);
        Task<IEnumerable<DoctorDto>> GetAllDoctorsAsync(ClaimsPrincipal user);
        Task<DoctorDto> CreateDoctorAsync(CreateDoctorDto createDoctorDto, ClaimsPrincipal user);
        Task<DoctorDto> CreateMyProfileAsync(CreateDoctorDto createDoctorDto, ClaimsPrincipal user);
        Task<bool> UpdateDoctorAsync(Guid id, DoctorDto updateDoctorDto, ClaimsPrincipal user);
        Task DeleteDoctorAsync(Guid id, ClaimsPrincipal user);
        Task<IEnumerable<DoctorDto>> GetDoctorsBySpecialtyAsync(string specializationName, ClaimsPrincipal user);
        Task<IEnumerable<DoctorDto>> GetAvailableDoctorsAsync(DateTime date, TimeSpan time);
        Task<int> GetDoctorsCountAsync(ClaimsPrincipal user);
        Task<IEnumerable<SelectListItem>> GetSpecializationsSelectListAsync();
    }
}
