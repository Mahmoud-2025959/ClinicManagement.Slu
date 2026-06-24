using ClinicManagement.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Domain.IRepository
{
    public interface IPatientRepository : IGenericRepository<Patient>
    {
        Task<Patient> GetByUserIdAsync(Guid userid);
        Task<IEnumerable<Patient>> GetPatientsWithUserInfoAsync();
        Task<Patient> GetPatientWithDetailsAsync(Guid id);
        Task<IEnumerable<Patient>> SearchPatientsAsync(string searchTerm);
    }

}
