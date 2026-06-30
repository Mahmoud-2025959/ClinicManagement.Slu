1. Overview
An integrated clinic management system—MediCare—built using Clean Architecture (4 layers) and .NET 9.0, featuring a dark medical theme and glassmorphism.
2-Architecture Layers
Layer	Project	Responsibility
Domain	ClinicManagement.Domain	Entities, Enums, Interfaces
Infrastructure	ClinicManagement.Infrastructure	EF Core, Repositories, JWT, Identity
Application	ClinicManagement.Application	Services, DTOs, Mapping (AutoMapper), Validation (FluentValidation), CQRS (MediatR)
Presentation	ClinicManagement.Web	MVC Controllers, Razor Views, CSS/JS
3. Technology Stack
Category	Technology
Runtime	.NET 8.0 (ASP.NET Core MVC)
Database	SQL Server + EF Core 8.0
Auth	ASP.NET Core Identity + JWT Bearer
ORM	Entity Framework Core (Code-First, Migrations)
Mapping	AutoMapper 12.0
Validation	FluentValidation 12.1
CQRS	MediatR 13.1
Logging	Serilog (Console + Rolling File)
UI	Bootstrap 5, Font Awesome 6, Inter Font
Frontend	MVC, jQuery, Custom CSS (Dark Medical Theme, Glassmorphism)
4. Entities (Domain)
ApplicationUser (IdentityUser<Guid>) — extended with FirstName, LastName, Gender, DOB, NationalId, IsActive
ApplicationRole (IdentityRole<Guid>)
Patient — FirstName, LastName, Email, Phone, BirthDate, Gender, BloodType, Height, Weight, Allergies, MedicalHistory, EmergencyContact, Insurance
Doctor — Name, Specialization, LicenseNumber, Qualifications, YearsOfExperience, Bio, ConsultationFee, WorkingDays, Start/EndTime
Specialization — Name, Description
DoctorSchedule — DayOfWeek, StartTime, EndTime, SlotDuration
Appointment — AppointmentNumber, Patient, Doctor, Date, Start/EndTime, Type, Status, Fee, PaymentStatus, Cancel/Complete/NoShow logic
MedicalRecord — Patient, Doctor, Appointment, Diagnosis, Symptoms, Treatment, Prescription, Lab/Imaging Results, Vitals (Temperature, BP, HR), FollowUp
RefreshToken
5. Enums
AppointmentStatus: Scheduled, Completed, Cancelled, NoShow, Pending
AppointmentType: GeneralCheckup, FollowUp, Consultation, Emergency, Routine, Specialist (with DisplayName attributes)
6. Features
Feature	Description
👤 Authentication & Authorization	Register/Login/Logout, Role-based (Admin, Doctor, Patient, Secretary), JWT API support
📊 Dashboard	Public landing page with Hero section, stats counters, features grid, testimonials, specialties showcase
👨‍⚕️ Doctor Management	CRUD, listing with search, profile pages, specialization filtering
🧑‍🤝‍🧑 Patient Management	CRUD, listing with search, detailed profile with medical history, quick stats (appointments count, record count)
📅 Appointment System	Booking (patient + secretary), rescheduling, cancellation, completion, today's schedule, full list, stepper UI
🩺 Medical Records	Create/Edit/View/Delete with full clinical data (diagnosis, vitals, prescriptions, lab/imaging), follow-up tracking
🔍 Global Search	Ctrl+K search bar in topbar with live filtering
📱 Responsive UI	Mobile hamburger menu, collapsible sidebar with localStorage persistence, scroll-to-top, page loader
🎨 Dark Theme	Custom CSS design system with CSS custom properties, glassmorphism cards, gradient buttons, custom scrollbar
🛡️ Granular Authorization	15+ authorization policies for fine-grained access control (e.g., Patient.ViewAll, MedicalRecord.Create)
7. Authorization Roles & Policies
Policy	Roles Allowed
AdminOnly	Admin
DoctorOnly	Doctor
PatientOnly	Patient
SecretaryOnly	Secretary
StaffOnly	Admin, Doctor, Secretary
MedicalRecord.View	Admin, Doctor, Patient
MedicalRecord.Create	Doctor, Admin
Appointment.ViewAll	Admin, Doctor, Secretary
CanManageUsers	Admin
CanAccessAdmin	Admin
and more...	
8. Controllers (7) & Actions (51)
Controller	Key Actions
AccountController	Register, Login, Logout, ChangePassword, AccessDenied, DebugClaims
HomeController	Index (Landing Page), Privacy, Error
DoctorController	List, Details, Create, Edit, Delete, Profile, Search, Available
PatientController	List, Create, Edit, Details, Profile, Search, Delete, Book, CreateProfile
AppointmentController	Book, MyAppointments, Today, All, Cancel, Reschedule, Complete, Details, Manage, Edit, Statistics, AvailableSlots
MedicalRecordController	Index, Details, Create, Edit, Delete
SecretaryController	Dashboard, NewAppointment, AppointmentList, CancelAppointment, GetAvailableSlots
9. Database
Provider: SQL Server
Migrations: EF Core Code-First with auto-migration on startup
Seed Data: Admin user (admin@gmail.com), Secretary user (secretary@clinic.com), 4 roles (Admin, Doctor, Patient, Secretary)
10. UI Highlights
Fixed sidebar with navigation sections (Main, Secretary, Clinical, Appointments, Account)
Collapse toggle with localStorage persistence
Top bar with breadcrumb, global search (Ctrl+K), notifications bell, user dropdown
Cards with glassmorphism effect and gradient top borders
KPI stat cards for dashboards
Stepper UI for appointment booking
Time slot grid for available appointments
Toast/SweetAlert-style alerts via TempData
Page loader spinner on initial load
Scroll-to-top floating button
3-column footer with brand, quick links, contact, social icons
11. Logging
Serilog with daily rolling file (logs/clinic-*.log)
Console sink during development
Enriches: LogContext, MachineName, ThreadId
SQL Logging: Only warnings and errors
12. Solution Structure
ClinicManagement.sln
├── ClinicManagement.Domain/         # Entities, Enums, Interfaces
├── ClinicManagement.Infrastructure/ # EF Core, Repositories, JWT, Identity
├── ClinicManagement.Application/    # Services, DTOs, Mapping, Validation, CQRS
└── ClinicManagement/               # ASP.NET Core MVC (Views, Controllers, wwwroot)
    ├── Controllers/                 # 7 Controllers
    ├── Views/                       # Razor Pages
    ├── wwwroot/
    │   ├── css/site.css            # Custom Design System (1481 lines)
    │   └── js/site.js              # All JavaScript
    └── appsettings.json            # Config (DB, JWT, Serilog)
