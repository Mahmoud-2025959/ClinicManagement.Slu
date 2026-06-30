using ClinicManagement.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Domain.IRepository
{
    public interface IDoctorRepository : IGenericRepository<Doctor>
    {
        Task<Doctor> GetByUserIdAsync(Guid userId);
        Task<IEnumerable<Doctor>> GetDoctorsWithUserInfoAsync();
        Task<Doctor> GetDoctorWithDetailsAsync(Guid id);
        Task<Doctor> GetDoctorWithSchedulesAsync(Guid id);
        Task<IEnumerable<Doctor>> GetDoctorsBySpecialtyAsync(string specializationName);
        //Task<IEnumerable<Doctor>> GetDoctorsBySpecialtyAsync(int experience);
        Task<IEnumerable<Doctor>> GetAvailableDoctorsAsync(DateTime date, TimeSpan time);
    }
}
