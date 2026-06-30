using System.ComponentModel.DataAnnotations;

namespace ClinicManagement.Domain.Enums
{
    public enum AppointmentType
    {
        [Display(Name = "General Checkup")]
        GeneralCheckup = 1,

        [Display(Name = "Follow-up")]
        FollowUp = 2,

        [Display(Name = "Consultation")]
        Consultation = 3,

        [Display(Name = "Emergency")]
        Emergency = 4,

        [Display(Name = "Routine")]
        Routine = 5,

        [Display(Name = "Specialist")]
        Specialist = 6
    }
}
