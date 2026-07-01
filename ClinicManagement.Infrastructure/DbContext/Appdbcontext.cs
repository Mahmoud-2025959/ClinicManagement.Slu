using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ClinicManagement.Infrastructure.DbContext
{
    public class AppDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Patient> Patients { get; set; }
        public DbSet<Doctor> Doctors { get; set; }
        public DbSet<Appointment> Appointments { get; set; }
        public DbSet<MedicalRecord> MedicalRecords { get; set; }
        public DbSet<Specialization> Specializations { get; set; }
        // REMOVED: DoctorSpecialization — now Doctor has direct SpecializationId FK
        public DbSet<DoctorSchedule> DoctorSchedules { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // -----------------------------
            //  ApplicationUser configuration
            // -----------------------------
            modelBuilder.Entity<ApplicationUser>(entity =>
            {
                entity.Property(u => u.firstname)
                      .IsRequired()
                      .HasMaxLength(50);

                entity.Property(u => u.lastname)
                      .IsRequired()
                      .HasMaxLength(50);

                entity.Property(u => u.profilepictureurl)
                      .HasMaxLength(500);

                entity.HasIndex(u => u.IsActive);
            });

            // -----------------------------
            // ApplicationRole configuration
            // -----------------------------
            modelBuilder.Entity<ApplicationRole>(entity =>
            {
                entity.Property(r => r.Description)
                      .HasMaxLength(200);
            });

            // -----------------------------
            // Patient ←→ ApplicationUser
            // -----------------------------
            modelBuilder.Entity<Patient>()
                .HasOne(p => p.User)
                .WithMany()
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.SetNull);

            // -----------------------------
            // Doctor ←→ ApplicationUser
            // -----------------------------
            modelBuilder.Entity<Doctor>()
                .HasOne(d => d.User)
                .WithMany()
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // -----------------------------
            // Doctor ←→ Specialization (FK)
            // -----------------------------
            modelBuilder.Entity<Doctor>()
                .HasOne(d => d.Specialization)
                .WithMany(s => s.Doctors)
                .HasForeignKey(d => d.SpecializationId)
                .OnDelete(DeleteBehavior.Restrict);

            // -----------------------------
            // Doctor Decimal Fix
            // -----------------------------
            modelBuilder.Entity<Doctor>()
                .Property(d => d.ConsultationFee)
                .HasPrecision(10, 2);

            // -----------------------------
            // Appointment relationships
            // -----------------------------
            modelBuilder.Entity<Appointment>()
                .HasOne(a => a.Patient)
                .WithMany(p => p.Appointments)
                .HasForeignKey(a => a.PatientId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Appointment>()
                .HasOne(a => a.Doctor)
                .WithMany(d => d.Appointments)
                .HasForeignKey(a => a.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            // Store enums as string in DB
            modelBuilder.Entity<Appointment>()
                .Property(a => a.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

            var appointmentTypeConverter = new ValueConverter<AppointmentType, string>(
                v => v.ToString(),
                v => ConvertToAppointmentType(v));

            modelBuilder.Entity<Appointment>()
                .Property(a => a.AppointmentType)
                .HasConversion(appointmentTypeConverter)
                .HasMaxLength(50);

            // Indexes
            modelBuilder.Entity<Appointment>()
                .HasIndex(a => new { a.DoctorId, a.AppointmentDate, a.StartTime });

            modelBuilder.Entity<Appointment>()
                .HasIndex(a => new { a.PatientId, a.AppointmentDate });

            modelBuilder.Entity<Appointment>()
                .HasIndex(a => a.Status);

            modelBuilder.Entity<Appointment>()
                .HasIndex(a => a.IsCancelled);

            modelBuilder.Entity<Appointment>()
                .HasIndex(a => a.IsCompleted);

            modelBuilder.Entity<Appointment>()
                .HasIndex(a => a.AppointmentDate);

            modelBuilder.Entity<Patient>()
                .HasIndex(p => p.UserId);

            modelBuilder.Entity<Doctor>()
                .HasIndex(d => d.UserId);

            modelBuilder.Entity<RefreshToken>()
                .HasIndex(rt => rt.Token);

            modelBuilder.Entity<RefreshToken>()
                .HasIndex(rt => new { rt.UserId, rt.IsRevoked });

            // -----------------------------
            // MedicalRecord relationships
            // -----------------------------
            modelBuilder.Entity<MedicalRecord>()
                .HasOne(m => m.Patient)
                .WithMany(p => p.MedicalRecords)
                .HasForeignKey(m => m.PatientId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MedicalRecord>()
                .HasOne(m => m.Doctor)
                .WithMany()
                .HasForeignKey(m => m.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MedicalRecord>()
                .HasOne(m => m.Appointment)
                .WithMany(a => a.MedicalRecords)
                .HasForeignKey(m => m.AppointmentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Decimal Fix
            modelBuilder.Entity<MedicalRecord>()
                .Property(m => m.Temperature)
                .HasPrecision(5, 2);

            // -----------------------------
            // Patient Decimal Fix
            // -----------------------------
            modelBuilder.Entity<Patient>()
                .Property(p => p.Height)
                .HasPrecision(5, 2);

            modelBuilder.Entity<Patient>()
                .Property(p => p.Weight)
                .HasPrecision(5, 2);

            // REMOVED: DoctorSpecialization many-to-many configuration
            // — now uses direct Doctor.SpecializationId FK

            modelBuilder.Entity<Appointment>()
    .Property(a => a.Fee)
    .HasPrecision(18, 2);

            // -----------------------------
            // DoctorSchedule configuration
            // -----------------------------
            modelBuilder.Entity<DoctorSchedule>()
                .HasOne(ds => ds.Doctor)
                .WithMany(d => d.Schedules)
                .HasForeignKey(ds => ds.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<DoctorSchedule>()
                .HasIndex(ds => new { ds.DoctorId, ds.DayOfWeek })
                .IsUnique();

            // -----------------------------
            // Make ALL relationships Restrict by default
            // (safe for Clinic systems)
            // -----------------------------
            foreach (var fk in modelBuilder.Model.GetEntityTypes()
                       .SelectMany(e => e.GetForeignKeys()))
            {
                fk.DeleteBehavior = DeleteBehavior.Restrict;
            }
        }

        private static AppointmentType ConvertToAppointmentType(string value)
        {
            if (Enum.TryParse<AppointmentType>(value, true, out var result))
                return result;

            return value switch
            {
                "Follow-up" or "Follow Up" => AppointmentType.FollowUp,
                "General Checkup" => AppointmentType.GeneralCheckup,
                _ => AppointmentType.GeneralCheckup
            };
        }
    }
}
