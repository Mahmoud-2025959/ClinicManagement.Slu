//using System;
//using System.Collections.Generic;
//using System.ComponentModel.DataAnnotations;
//using System.ComponentModel.DataAnnotations.Schema;
//using System.Linq;
//using System.Text;
//using System.Threading.Tasks;

//namespace ClinicManagement.Domain.Entities
//{
//    public class UserRole
//    {
//        [Key]
//        public Guid Id { get; set; }
//        public string RoleName { get; set; }
//        [ForeignKey("Role")]
//        public Guid RoleId { get; set; }
//        public ApplicationRole Role { get; set; }
//        [ForeignKey("User")]
//        public Guid Userid { get; set; }
//        public ApplicationUser User { get; set; }
//    }
//}
