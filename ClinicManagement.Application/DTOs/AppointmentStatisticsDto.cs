using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Application.DTOs
{
    public class AppointmentStatisticsDto
    {
        [Display(Name = "Total Appointments")]
        public int TotalAppointments { get; set; }

        [Display(Name = "Today's Appointments")]
        public int TodaysAppointments { get; set; }

        [Display(Name = "Upcoming Appointments")]
        public int UpcomingAppointments { get; set; }

        [Display(Name = "Completed Appointments")]
        public int CompletedAppointments { get; set; }

        [Display(Name = "Cancelled Appointments")]
        public int CancelledAppointments { get; set; }

        [Display(Name = "Pending Appointments")]
        public int PendingAppointments { get; set; }

        [Display(Name = "No Show Appointments")]
        public int NoShowAppointments { get; set; }

        [Display(Name = "Average Daily Appointments")]
        public double AverageDailyAppointments { get; set; }

        [Display(Name = "Most Busy Day")]
        public string MostBusyDay { get; set; } = string.Empty;

        [Display(Name = "Most Booked Doctor")]
        public string MostBookedDoctor { get; set; } = string.Empty;

        [Display(Name = "Most Common Appointment Type")]
        public string MostCommonAppointmentType { get; set; } = string.Empty;

        [Display(Name = "Revenue This Month")]
        [DataType(DataType.Currency)]
        public decimal RevenueThisMonth { get; set; }

        [Display(Name = "Revenue This Year")]
        [DataType(DataType.Currency)]
        public decimal RevenueThisYear { get; set; }

        [Display(Name = "Total Revenue")]
        [DataType(DataType.Currency)]
        public decimal TotalRevenue { get; set; }

        [Display(Name = "Monthly Appointments")]
        public Dictionary<string, int> MonthlyAppointments { get; set; } = new Dictionary<string, int>();

        [Display(Name = "Appointments by Status")]
        public Dictionary<string, int> AppointmentsByStatus { get; set; } = new Dictionary<string, int>();

        [Display(Name = "Appointments by Type")]
        public Dictionary<string, int> AppointmentsByType { get; set; } = new Dictionary<string, int>();

        [Display(Name = "Top Doctors by Appointments")]
        public Dictionary<string, int> TopDoctors { get; set; } = new Dictionary<string, int>();

        [Display(Name = "Top Patients by Appointments")]
        public Dictionary<string, int> TopPatients { get; set; } = new Dictionary<string, int>();

        [Display(Name = "Average Appointment Duration")]
        public TimeSpan AverageAppointmentDuration { get; set; }

        [Display(Name = "Formatted Average Duration")]
        public string FormattedAverageDuration => AverageAppointmentDuration.ToString(@"hh\:mm");

        [Display(Name = "Cancellation Rate")]
        [DisplayFormat(DataFormatString = "{0:P2}")]
        public double CancellationRate { get; set; }

        [Display(Name = "Completion Rate")]
        [DisplayFormat(DataFormatString = "{0:P2}")]
        public double CompletionRate { get; set; }

        [Display(Name = "Revenue Growth")]
        [DisplayFormat(DataFormatString = "{0:P2}")]
        public decimal RevenueGrowth { get; set; }
    }
}
