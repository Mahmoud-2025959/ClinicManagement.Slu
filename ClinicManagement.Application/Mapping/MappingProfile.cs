using AutoMapper;
using ClinicManagement.Application.DTOs;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Application.Mapping
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            // Patient Mappings
            CreateMap<Patient, PatientDto>()
                .ForMember(dest => dest.FirstName, opt => opt.MapFrom(src => src.FirstName ?? src.User.firstname))
                .ForMember(dest => dest.LastName, opt => opt.MapFrom(src => src.LastName ?? src.User.lastname))
                .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.Email ?? src.User.Email))
                .ForMember(dest => dest.Phone, opt => opt.MapFrom(src => src.Phone ?? src.User.PhoneNumber))
                .ForMember(dest => dest.DateOfBirth, opt => opt.MapFrom(src =>
                    src.BirthDate != default ? src.BirthDate : src.User.dateofbirth))
                .ForMember(dest => dest.Gender, opt => opt.MapFrom(src => src.Gender ?? src.User.Gender))
                .ForMember(dest => dest.TotalAppointments, opt => opt.MapFrom(src => src.Appointments.Count));

            CreateMap<CreatePatientDto, Patient>();
            CreateMap<UpdatePatientDto, Patient>()
                .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));

            // Doctor Mappings (consolidated — was duplicated)
            CreateMap<Doctor, DoctorDto>()
                .ForMember(dest => dest.FirstName, opt => opt.MapFrom(src =>
                    src.User != null ? src.User.firstname : ""))
                .ForMember(dest => dest.LastName, opt => opt.MapFrom(src =>
                    src.User != null ? src.User.lastname : ""))
                .ForMember(dest => dest.Email, opt => opt.MapFrom(src =>
                    src.User != null ? src.User.Email : ""))
                .ForMember(dest => dest.PhoneNumber, opt => opt.MapFrom(src =>
                    src.User != null ? src.User.PhoneNumber : ""))
                .ForMember(dest => dest.SpecializationName, opt => opt.MapFrom(src =>
                    src.Specialization != null ? src.Specialization.Name : ""))
                .ForMember(dest => dest.FullName, opt => opt.MapFrom(src =>
                    src.User != null ? $"Dr. {src.User.firstname} {src.User.lastname}" : ""));

            CreateMap<CreateDoctorDto, Doctor>();
            CreateMap<UpdateDoctorDto, Doctor>()
                .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));

            CreateMap<DoctorDto, Doctor>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                .ForMember(dest => dest.User, opt => opt.Ignore())
                .ForMember(dest => dest.Specialization, opt => opt.Ignore());

            // Appointment Mappings (consolidated — was duplicated)
            CreateMap<Appointment, AppointmentDto>()
                .ForMember(dest => dest.DoctorSpecialty,
                    opt => opt.MapFrom(src => src.Doctor != null
                        ? (src.Doctor.Specialization != null ? src.Doctor.Specialization.Name : "N/A")
                        : "N/A"))
                .ForMember(dest => dest.DoctorSpecialization,
                    opt => opt.MapFrom(src => src.Doctor != null
                        ? (src.Doctor.Specialization != null ? src.Doctor.Specialization.Name : "N/A")
                        : "N/A"))
                .ForMember(dest => dest.PatientName,
                    opt => opt.MapFrom(src =>
                        src.Patient != null ?
                        (!string.IsNullOrEmpty(src.Patient.FirstName)
                            ? $"{src.Patient.FirstName} {src.Patient.LastName}"
                            : src.Patient.User != null
                                ? $"{src.Patient.User.firstname} {src.Patient.User.lastname}"
                                : "N/A")
                        : "N/A"))
                .ForMember(dest => dest.DoctorName,
                    opt => opt.MapFrom(src =>
                        src.Doctor != null ?
                        (!string.IsNullOrEmpty(src.Doctor.Name)
                            ? $"Dr. {src.Doctor.Name}"
                            : src.Doctor.User != null
                                ? $"Dr. {src.Doctor.User.firstname} {src.Doctor.User.lastname}"
                                : "N/A")
                        : "N/A"))
                .ForMember(dest => dest.PatientEmail,
                    opt => opt.MapFrom(src => src.Patient != null
                        ? (!string.IsNullOrEmpty(src.Patient.Email)
                            ? src.Patient.Email
                            : src.Patient.User != null
                                ? src.Patient.User.Email
                                : "")
                        : ""))
                .ForMember(dest => dest.PatientPhone,
                    opt => opt.MapFrom(src => src.Patient != null
                        ? (!string.IsNullOrEmpty(src.Patient.Phone)
                            ? src.Patient.Phone
                            : src.Patient.User != null
                                ? src.Patient.User.PhoneNumber
                                : "")
                        : ""))
                .ForMember(dest => dest.PatientGender,
                    opt => opt.MapFrom(src => src.Patient != null
                        ? src.Patient.Gender ?? (src.Patient.User != null ? src.Patient.User.Gender : null) ?? ""
                        : ""))
                .ForMember(dest => dest.PatientAddress,
                    opt => opt.MapFrom(src => src.Patient != null
                        ? src.Patient.Address ?? ""
                        : ""))
                .ForMember(dest => dest.PatientAge,
                    opt => opt.MapFrom(src =>
                        src.Patient != null && src.Patient.BirthDate != default
                        ? (DateTime.Today.Year - src.Patient.BirthDate.Year
                            - (src.Patient.BirthDate.Date > DateTime.Today.AddYears(-(DateTime.Today.Year - src.Patient.BirthDate.Year)) ? 1 : 0))
                        : 0))
                .ForMember(dest => dest.DoctorContact,
                    opt => opt.MapFrom(src => src.Doctor != null
                        ? src.Doctor.User != null ? src.Doctor.User.Email ?? "" : ""
                        : ""))
                .ForMember(dest => dest.Duration,
                    opt => opt.MapFrom(src => src.EndTime - src.StartTime));

            CreateMap<CreateAppointmentDto, Appointment>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.AppointmentNumber, opt => opt.Ignore())
                .ForMember(dest => dest.Status, opt => opt.MapFrom(_ => AppointmentStatus.Scheduled))
                .ForMember(dest => dest.IsCancelled, opt => opt.MapFrom(_ => false))
                .ForMember(dest => dest.IsCompleted, opt => opt.MapFrom(_ => false))
                .ForMember(dest => dest.PaymentStatus, opt => opt.MapFrom(_ => "Pending"))
                .ForMember(dest => dest.CreatedDate, opt => opt.MapFrom(_ => DateTime.UtcNow))
                .ForMember(dest => dest.LastModifiedDate, opt => opt.MapFrom(_ => DateTime.UtcNow));

            CreateMap<UpdateAppointmentDto, Appointment>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.PatientId, opt => opt.Ignore())
                .ForMember(dest => dest.AppointmentNumber, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.LastModifiedDate, opt => opt.MapFrom(_ => DateTime.UtcNow));

            // Reschedule Appointment Mapping
            CreateMap<RescheduleAppointmentDto, Appointment>()
                .ForMember(dest => dest.AppointmentDate, opt => opt.MapFrom(src => src.NewAppointmentDate))
                .ForMember(dest => dest.StartTime, opt => opt.MapFrom(src => src.NewStartTime))
                .ForMember(dest => dest.EndTime, opt => opt.MapFrom(src => src.NewEndTime))
                .ForMember(dest => dest.RescheduleReason, opt => opt.MapFrom(src => src.RescheduleReason))
                .ForMember(dest => dest.LastModifiedDate, opt => opt.MapFrom(_ => DateTime.UtcNow));

            // Statistics
            CreateMap<AppointmentStatisticsDto, AppointmentStatisticsDto>();
            CreateMap<Appointment, AppointmentStatisticsDto>()
                .ForMember(dest => dest.TotalAppointments, opt => opt.Ignore())
                .ForMember(dest => dest.TodayAppointments, opt => opt.Ignore())
                .ForMember(dest => dest.UpcomingAppointments, opt => opt.Ignore())
                .ForMember(dest => dest.CompletedAppointments, opt => opt.Ignore())
                .ForMember(dest => dest.CancelledAppointments, opt => opt.Ignore())
                .ForMember(dest => dest.PendingAppointments, opt => opt.Ignore())
                .ForMember(dest => dest.TotalRevenue, opt => opt.Ignore())
                .ForMember(dest => dest.NewPatientsThisMonth, opt => opt.Ignore());

            // MedicalRecord Mappings
            CreateMap<MedicalRecord, MedicalRecordDto>()
                .ForMember(dest => dest.PatientName, opt => opt.MapFrom(src =>
                    src.Patient != null
                        ? (!string.IsNullOrEmpty(src.Patient.FirstName)
                            ? $"{src.Patient.FirstName} {src.Patient.LastName}"
                            : src.Patient.User != null
                                ? $"{src.Patient.User.firstname} {src.Patient.User.lastname}"
                                : "N/A")
                        : "N/A"))
                .ForMember(dest => dest.DoctorName, opt => opt.MapFrom(src =>
                    src.Doctor != null
                        ? (!string.IsNullOrEmpty(src.Doctor.Name)
                            ? $"Dr. {src.Doctor.Name}"
                            : src.Doctor.User != null
                                ? $"Dr. {src.Doctor.User.firstname} {src.Doctor.User.lastname}"
                                : "")
                        : ""));

            CreateMap<CreateMedicalRecordDto, MedicalRecord>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.Patient, opt => opt.Ignore())
                .ForMember(dest => dest.Doctor, opt => opt.Ignore())
                .ForMember(dest => dest.Appointment, opt => opt.Ignore());

            CreateMap<UpdateMedicalRecordDto, MedicalRecord>()
                .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));

            // DoctorSchedule Mappings
            CreateMap<DoctorSchedule, DoctorScheduleDto>();
        }
    }
}