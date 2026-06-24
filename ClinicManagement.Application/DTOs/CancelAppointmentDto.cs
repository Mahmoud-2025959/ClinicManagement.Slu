using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Application.DTOs
{
    public class CancelAppointmentDto
    {
        [Required(ErrorMessage = "Cancellation reason is required")]
        [Display(Name = "Cancellation Reason")]
        [StringLength(500, ErrorMessage = "Reason cannot exceed 500 characters")]
        public string CancellationReason { get; set; } = string.Empty;

        [Display(Name = "Refund Payment")]
        public bool RefundPayment { get; set; } = false;
    }
}
