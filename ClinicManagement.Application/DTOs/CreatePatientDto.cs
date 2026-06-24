using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Application.DTOs
{
    public class CreatePatientDto
    {
        public CreatePatientDto()
        {
            
        }
        [Required(ErrorMessage = "First name is required")]
        [StringLength(50, ErrorMessage = "First name cannot be longer than 50 characters")]
        public string FirstName { get; set; }

        [Required(ErrorMessage = "Last name is required")]
        [StringLength(50, ErrorMessage = "Last name cannot be longer than 50 characters")]
        public string LastName { get; set; }

        [Required(ErrorMessage = "Date of birth is required")]
        [DataType(DataType.Date)]
        public DateTime BirthDate { get; set; }

        [Required(ErrorMessage = "Gender is required")]
        public string Gender { get; set; }

        [Phone(ErrorMessage = "Invalid phone number")]
        public string PhoneNumber { get; set; }

        [StringLength(200, ErrorMessage = "Address cannot be longer than 200 characters")]
        public string Address { get; set; }
        [Required(ErrorMessage = "Phone is required")]
        [Phone(ErrorMessage = "Invalid phone number")]
        public string Phone { get; set; }
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email address")]
        public string Email { get; set; }

        public Guid UserId { get; set; }

        [StringLength(10)]
        public string BloodType { get; set; }
        public decimal Height { get; set; }
        public decimal Weight { get; set; }
        [StringLength(500)]
        public string Allergies { get; set; }
        [StringLength(1000)]
        public string MedicalHistory { get; set; }
        [StringLength(100)]
        public string InsuranceProvider { get; set; }
        [StringLength(50)]
        public string InsurancePolicyNumber { get; set; }
        [StringLength(50, ErrorMessage = "Emergency contact name cannot be longer than 50 characters")]
        public string EmergencyContactName { get; set; }


        [Phone(ErrorMessage = "Invalid emergency contact phone")]
        public string EmergencyContactPhone { get; set; }

        public string FullName => $"{FirstName} {LastName}";
        public string? EmergencyContactPhoneNumber { get; set; }

    }
}
















// جعل هذه الحقول اختيارية
 // إزالة الـ Required
 // إزالة الـ Required

 // إزالة الـ Required

 // إزالة الـ Required

 // إزالة الـ Required

 // إزالة الـ Required

