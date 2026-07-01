using ClinicManagement.Application.Contracts;
using ClinicManagement.Application.Services;
using ClinicManagement.Domain.Constants;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.IRepository;
using ClinicManagement.Infrastructure.DbContext;
using ClinicManagement.Infrastructure.Models;
using ClinicManagement.Infrastructure.Repository;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClinicManagement.Application.Configuration
{
    public static class AppConfiguration
    {
        public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
        { // JWT setup
            services.Configure<JwtOptions>(configuration.GetSection("Jwt"));
            var jwtSection = configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();

            services.AddAuthentication()
                .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
                {
                    options.RequireHttpsMetadata = false;
                    options.SaveToken = true;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = jwtSection.Issuer,
                        ValidateAudience = true,
                        ValidAudience = jwtSection.Audience,
                        ValidateLifetime = true,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSection.SigningKey)),
                        ClockSkew = TimeSpan.Zero
                    };
                    options.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = context =>
                        {
                            Console.WriteLine($"TOKEN: {context.Token}");
                            return Task.CompletedTask;
                        },

                        OnTokenValidated = context =>
                        {
                            Console.WriteLine("JWT VALIDATED");
                            return Task.CompletedTask;
                        },

                        OnAuthenticationFailed = context =>
                        {
                            Console.WriteLine($"JWT FAILED: {context.Exception.Message}");
                            return Task.CompletedTask;
                        },

                        OnChallenge = context =>
                        {
                            Console.WriteLine("JWT CHALLENGE");
                            return Task.CompletedTask;
                        }
                    };
                });
            // Authorization Policies
            services.AddAuthorization(options =>
            {
                // Basic Role Policies
                options.AddPolicy(Policies.AdminOnly, policy => policy.RequireRole(Roles.Admin));
                options.AddPolicy(Policies.DoctorOnly, policy => policy.RequireRole(Roles.Doctor));
                options.AddPolicy(Policies.PatientOnly, policy => policy.RequireRole(Roles.Patient));
                options.AddPolicy(Policies.SecretaryOnly, policy => policy.RequireRole(Roles.Secretary));
                options.AddPolicy(Policies.AdminOrDoctor, policy => policy.RequireRole(Roles.Admin, Roles.Doctor));
                options.AddPolicy(Policies.StaffOnly, policy => policy.RequireRole(Roles.Admin, Roles.Doctor, Roles.Secretary));

                // Patient Policies
                options.AddPolicy(Policies.PatientViewAll, policy => policy.RequireRole(Roles.Admin, Roles.Doctor, Roles.Secretary));
                options.AddPolicy(Policies.PatientCreate, policy => policy.RequireRole(Roles.Admin, Roles.Doctor, Roles.Secretary));
                options.AddPolicy(Policies.PatientEdit, policy => policy.RequireRole(Roles.Admin, Roles.Doctor, Roles.Patient));
                options.AddPolicy(Policies.PatientViewProfile, policy => policy.RequireRole(Roles.Admin, Roles.Doctor, Roles.Patient, Roles.Secretary));
                options.AddPolicy(Policies.PatientDelete, policy => policy.RequireRole(Roles.Admin));
                options.AddPolicy(Policies.PatientManage, policy => policy.RequireRole(Roles.Admin, Roles.Doctor, Roles.Secretary));

                // Appointment Policies
                options.AddPolicy(Policies.AppointmentViewAll, policy => policy.RequireRole(Roles.Admin, Roles.Doctor, Roles.Secretary));
                options.AddPolicy(Policies.AppointmentCreate, policy => policy.RequireRole(Roles.Patient, Roles.Admin, Roles.Doctor, Roles.Secretary));
                options.AddPolicy(Policies.AppointmentViewMy, policy => policy.RequireAuthenticatedUser());
                options.AddPolicy(Policies.AppointmentEdit, policy => policy.RequireRole(Roles.Admin, Roles.Doctor, Roles.Secretary));
                options.AddPolicy(Policies.AppointmentCancel, policy => policy.RequireRole(Roles.Patient, Roles.Admin, Roles.Doctor, Roles.Secretary));
                options.AddPolicy(Policies.AppointmentManage, policy => policy.RequireRole(Roles.Admin, Roles.Doctor, Roles.Secretary));

                // Doctor Policies
                options.AddPolicy(Policies.DoctorViewAll, policy => policy.RequireAuthenticatedUser());
                options.AddPolicy(Policies.DoctorCreate, policy => policy.RequireRole(Roles.Admin));
                options.AddPolicy(Policies.DoctorEdit, policy => policy.RequireRole(Roles.Admin, Roles.Doctor));
                options.AddPolicy(Policies.DoctorViewProfile, policy => policy.RequireRole(Roles.Admin, Roles.Doctor));
                options.AddPolicy(Policies.DoctorManage, policy => policy.RequireRole(Roles.Admin));

                // Medical Records Policies
                options.AddPolicy(Policies.MedicalRecordView, policy => policy.RequireRole(Roles.Admin, Roles.Doctor, Roles.Patient));
                options.AddPolicy(Policies.MedicalRecordCreate, policy => policy.RequireRole(Roles.Doctor, Roles.Admin));
                options.AddPolicy(Policies.MedicalRecordEdit, policy => policy.RequireRole(Roles.Doctor, Roles.Admin));
                options.AddPolicy(Policies.MedicalRecordManage, policy => policy.RequireRole(Roles.Admin, Roles.Doctor));

                // General Policies
                options.AddPolicy("SomeOtherPolicy", policy => policy.RequireAuthenticatedUser());
                options.AddPolicy(Policies.CanViewReports, policy => policy.RequireRole(Roles.Admin, Roles.Doctor));
                options.AddPolicy(Policies.CanManageUsers, policy => policy.RequireRole(Roles.Admin));
                options.AddPolicy(Policies.CanAccessAdmin, policy => policy.RequireRole(Roles.Admin));

                // Default Policy
                options.DefaultPolicy = new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .Build();
            });

            // Identity
            services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequiredLength = 6;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireLowercase = false;
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = false;
            })
                .AddEntityFrameworkStores<AppDbContext>()
                .AddDefaultTokenProviders().
                AddRoles<ApplicationRole>();


            // Register application services here
            services.AddScoped<IAccountService, AccountService>();
            services.AddScoped<ITokenService, TokenService>();
            services.AddScoped<IApplicationUserManager, ApplicationUserManager>();
            services.AddScoped<IAccountService, AccountService>();
            services.AddScoped<IAppointmentService, AppointmentService>();
            services.AddScoped<IDoctorService, DoctorService>();
            services.AddScoped<IPatientService, PatientService>();
            services.AddScoped<IMedicalRecordService, MedicalRecordService>();

            return services;
        }

    }
}
