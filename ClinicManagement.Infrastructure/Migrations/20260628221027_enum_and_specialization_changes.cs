using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class enum_and_specialization_changes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DoctorSpecializations");

            // 1. Create Specializations table if not exists + seed standard entries
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Specializations')
                BEGIN
                    CREATE TABLE [Specializations] (
                        [Id] uniqueidentifier NOT NULL DEFAULT NEWSEQUENTIALID(),
                        [Name] nvarchar(100) NOT NULL,
                        [Description] nvarchar(500) NOT NULL DEFAULT '',
                        [IsActive] bit NOT NULL DEFAULT 1,
                        [CreatedAt] datetime2 NOT NULL DEFAULT GETUTCDATE(),
                        [UpdatedAt] datetime2 NOT NULL DEFAULT GETUTCDATE(),
                        CONSTRAINT [PK_Specializations] PRIMARY KEY ([Id])
                    );
                END
            ");

            // 2. Seed standard specializations (skip if already exist)
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM Specializations WHERE Name = 'General')
                BEGIN
                    INSERT INTO Specializations (Id, Name, Description, IsActive, CreatedAt, UpdatedAt) VALUES
                    (NEWID(), 'General', 'General Practice', 1, GETUTCDATE(), GETUTCDATE()),
                    (NEWID(), 'Cardiology', 'Heart and cardiovascular system', 1, GETUTCDATE(), GETUTCDATE()),
                    (NEWID(), 'Dermatology', 'Skin, hair and nails', 1, GETUTCDATE(), GETUTCDATE()),
                    (NEWID(), 'Neurology', 'Nervous system', 1, GETUTCDATE(), GETUTCDATE()),
                    (NEWID(), 'Pediatrics', 'Children''s health', 1, GETUTCDATE(), GETUTCDATE()),
                    (NEWID(), 'Orthopedics', 'Musculoskeletal system', 1, GETUTCDATE(), GETUTCDATE()),
                    (NEWID(), 'Gynecology', 'Women''s reproductive health', 1, GETUTCDATE(), GETUTCDATE()),
                    (NEWID(), 'Ophthalmology', 'Eye care', 1, GETUTCDATE(), GETUTCDATE()),
                    (NEWID(), 'Psychiatry', 'Mental health', 1, GETUTCDATE(), GETUTCDATE()),
                    (NEWID(), 'Other', 'Other specialties', 1, GETUTCDATE(), GETUTCDATE())
                END
            ");

            // 3. Add SpecializationId as nullable first (data migration step)
            migrationBuilder.AddColumn<Guid>(
                name: "SpecializationId",
                table: "Doctors",
                type: "uniqueidentifier",
                nullable: true);

            // 4. Migrate existing Doctor.Specialty values to SpecializationId FK
            //    For unmatched specialties, link to 'General' specialization
            migrationBuilder.Sql(@"
                UPDATE d
                SET d.SpecializationId = COALESCE(
                    (SELECT s.Id FROM Specializations s WHERE s.Name = d.Specialty),
                    (SELECT s.Id FROM Specializations s WHERE s.Name = 'General')
                )
                FROM Doctors d
                WHERE d.SpecializationId IS NULL
            ");

            // 5. Now make SpecializationId non-nullable
            migrationBuilder.AlterColumn<Guid>(
                name: "SpecializationId",
                table: "Doctors",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            // 6. Drop the old Specialty column
            migrationBuilder.DropColumn(
                name: "Specialty",
                table: "Doctors");

            // 7. Alter Status column to match enum max length
            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "Appointments",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateIndex(
                name: "IX_Doctors_SpecializationId",
                table: "Doctors",
                column: "SpecializationId");

            migrationBuilder.AddForeignKey(
                name: "FK_Doctors_Specializations_SpecializationId",
                table: "Doctors",
                column: "SpecializationId",
                principalTable: "Specializations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Restore Specialty column from Specialization.Name before dropping SpecializationId
            migrationBuilder.AddColumn<string>(
                name: "Specialty",
                table: "Doctors",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.Sql(@"
                UPDATE d
                SET d.Specialty = COALESCE(s.Name, 'General')
                FROM Doctors d
                LEFT JOIN Specializations s ON s.Id = d.SpecializationId
            ");

            // Make nullable first, then drop
            migrationBuilder.AlterColumn<Guid>(
                name: "SpecializationId",
                table: "Doctors",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.DropForeignKey(
                name: "FK_Doctors_Specializations_SpecializationId",
                table: "Doctors");

            migrationBuilder.DropIndex(
                name: "IX_Doctors_SpecializationId",
                table: "Doctors");

            migrationBuilder.DropColumn(
                name: "SpecializationId",
                table: "Doctors");

            // Now make Specialty non-nullable
            migrationBuilder.Sql("UPDATE Doctors SET Specialty = 'General' WHERE Specialty IS NULL");
            migrationBuilder.AlterColumn<string>(
                name: "Specialty",
                table: "Doctors",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "Appointments",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.CreateTable(
                name: "DoctorSpecializations",
                columns: table => new
                {
                    DoctorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SpecializationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DoctorSpecializations", x => new { x.DoctorId, x.SpecializationId });
                    table.ForeignKey(
                        name: "FK_DoctorSpecializations_Doctors_DoctorId",
                        column: x => x.DoctorId,
                        principalTable: "Doctors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DoctorSpecializations_Specializations_SpecializationId",
                        column: x => x.SpecializationId,
                        principalTable: "Specializations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DoctorSpecializations_SpecializationId",
                table: "DoctorSpecializations",
                column: "SpecializationId");
        }
    }
}
