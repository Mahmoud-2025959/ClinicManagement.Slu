using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Application.DTOs
{
    public class DoctorWithSchedulesDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public Guid SpecializationId { get; set; }
        public string SpecializationName { get; set; } = string.Empty;
        public List<DoctorScheduleDto> Schedules { get; set; } = new();
    }
}
