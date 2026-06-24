using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Domain.Entities
{
    public class DoctorSpecialization : BaseEntity
    {
        public Guid DoctorId { get; set; }
        public Guid SpecializationId { get; set; }

        // Navigation Properties
        public Doctor Doctor { get; set; }
        public Specialization Specialization { get; set; }
    }
}
