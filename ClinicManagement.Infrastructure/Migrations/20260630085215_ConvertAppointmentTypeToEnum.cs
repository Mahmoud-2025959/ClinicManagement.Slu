using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ConvertAppointmentTypeToEnum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Convert existing data to new enum format
            migrationBuilder.Sql(@"
                UPDATE Appointments SET AppointmentType = 'GeneralCheckup' WHERE AppointmentType = 'General Checkup';
                UPDATE Appointments SET AppointmentType = 'FollowUp' WHERE AppointmentType = 'Follow-up' OR AppointmentType = 'Follow Up';
                UPDATE Appointments SET AppointmentType = 'Consultation' WHERE AppointmentType = 'Consultation';
                UPDATE Appointments SET AppointmentType = 'Emergency' WHERE AppointmentType = 'Emergency';
                UPDATE Appointments SET AppointmentType = 'Routine' WHERE AppointmentType = 'Routine';
                UPDATE Appointments SET AppointmentType = 'Specialist' WHERE AppointmentType = 'Specialist';
                UPDATE Appointments SET AppointmentType = 'GeneralCheckup' WHERE AppointmentType NOT IN ('GeneralCheckup','FollowUp','Consultation','Emergency','Routine','Specialist');
            ");

            migrationBuilder.AlterColumn<string>(
                name: "AppointmentType",
                table: "Appointments",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Convert back to original format
            migrationBuilder.Sql(@"
                UPDATE Appointments SET AppointmentType = 'General Checkup' WHERE AppointmentType = 'GeneralCheckup';
                UPDATE Appointments SET AppointmentType = 'Follow-up' WHERE AppointmentType = 'FollowUp';
                UPDATE Appointments SET AppointmentType = 'Consultation' WHERE AppointmentType = 'Consultation';
                UPDATE Appointments SET AppointmentType = 'Emergency' WHERE AppointmentType = 'Emergency';
                UPDATE Appointments SET AppointmentType = 'Routine' WHERE AppointmentType = 'Routine';
                UPDATE Appointments SET AppointmentType = 'Specialist' WHERE AppointmentType = 'Specialist';
            ");

            migrationBuilder.AlterColumn<string>(
                name: "AppointmentType",
                table: "Appointments",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);
        }
    }
}
