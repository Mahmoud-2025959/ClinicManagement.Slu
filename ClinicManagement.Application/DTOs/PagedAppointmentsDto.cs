using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Application.DTOs
{
    public class PagedAppointmentsDto
    {
        [Display(Name = "Appointments")]
        public List<AppointmentDto> Appointments { get; set; } = new List<AppointmentDto>();

        [Display(Name = "Total Count")]
        public int TotalCount { get; set; }

        [Display(Name = "Page Number")]
        public int PageNumber { get; set; }

        [Display(Name = "Page Size")]
        public int PageSize { get; set; }

        [Display(Name = "Total Pages")]
        public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);

        [Display(Name = "Has Previous")]
        public bool HasPrevious => PageNumber > 1;

        [Display(Name = "Has Next")]
        public bool HasNext => PageNumber < TotalPages;
    }
}
