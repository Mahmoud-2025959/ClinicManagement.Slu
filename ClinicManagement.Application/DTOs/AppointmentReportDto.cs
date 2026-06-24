using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Application.DTOs
{
    public class AppointmentReportDto
    {
        [Display(Name = "Report Type")]
        public string ReportType { get; set; } = string.Empty; // Daily, Weekly, Monthly, Yearly

        [Display(Name = "Start Date")]
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; }

        [Display(Name = "End Date")]
        [DataType(DataType.Date)]
        public DateTime EndDate { get; set; }

        [Display(Name = "Doctor ID")]
        public Guid? DoctorId { get; set; }

        [Display(Name = "Patient ID")]
        public Guid? PatientId { get; set; }

        [Display(Name = "Status")]
        public string? Status { get; set; }

        [Display(Name = "Format")]
        public string Format { get; set; } = "PDF"; // PDF, Excel, CSV

        [Display(Name = "Include Charts")]
        public bool IncludeCharts { get; set; } = true;

        [Display(Name = "Include Statistics")]
        public bool IncludeStatistics { get; set; } = true;

        [Display(Name = "Include Details")]
        public bool IncludeDetails { get; set; } = true;
    }
}
