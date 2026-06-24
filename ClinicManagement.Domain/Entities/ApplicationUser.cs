using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Domain.Entities
{
    public class ApplicationUser : IdentityUser<Guid>
    {
        

        public string firstname { get; set; }
        public string lastname { get; set; }
        public DateTime? dateofbirth { get; set; }
        public string? address { get; set; }
        public string? city { get; set; }
        public string? country { get; set; }
        public string? profilepictureurl { get; set; }
        //public string Role { get; set; }

        public string Gender { get; set; }
        public DateTime DOB { get; set; }
        public string NationalId { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public DateTime? LastActiveTime { get; set; }
        public DateTime RequestedDeleteAt { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime? LastLogin { get; set; }

        //public ICollection<UserRole> UserRoles { get; set; }
    }
   
}
