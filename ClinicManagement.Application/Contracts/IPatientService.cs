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
    public interface IPatientService
    {
        Task<List<SelectListItem>> GetPatientsAsSelectListAsync(ClaimsPrincipal user);
        Task<PatientDto> GetPatientByIdAsync(Guid id, ClaimsPrincipal user);
        Task<IEnumerable<PatientDto>> GetAllPatientsAsync(ClaimsPrincipal user);
        Task<PatientDto> CreatePatientAsync(CreatePatientDto createPatientDto, ClaimsPrincipal user);
        Task UpdatePatientAsync(Guid id, UpdatePatientDto updatePatientDto, ClaimsPrincipal user);
        Task DeletePatientAsync(Guid id, ClaimsPrincipal user);
        Task<IEnumerable<PatientDto>> SearchPatientsAsync(string searchTerm, ClaimsPrincipal user);
        Task<int> GetPatientsCountAsync(ClaimsPrincipal user);
        Task<PatientDto> GetCurrentPatientAsync(ClaimsPrincipal user);
        Task<PatientDto> GetOrCreateCurrentPatientAsync(ClaimsPrincipal user);
        Task<PatientDto> CreatePatientForCurrentUserAsync(CreatePatientDto createPatientDto, ClaimsPrincipal user);
        Task<PatientDto> CreateQuickPatientAsync(CreatePatientDto createPatientDto, ClaimsPrincipal user);

    }
}
