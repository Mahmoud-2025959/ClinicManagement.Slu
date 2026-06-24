using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Application.DTOs
{
    public class AppointmentResult
    {
        public bool IsSuccess { get; set; }
        public string? Error { get; set; }
        public int AppointmentId { get; set; }

        public static AppointmentResult Success(int appointmentId)
            => new() { IsSuccess = true, AppointmentId = appointmentId };

        public static AppointmentResult Failure(string error)
            => new() { IsSuccess = false, Error = error };
    }
}
