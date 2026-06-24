using ClinicManagement.Application.Configuration;
using ClinicManagement.Application.Mapping;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Infrastructure.Configuration;
using ClinicManagement.Infrastructure.DbContext;
using ClinicManagement.Infrastructure.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Serilog
builder.Host.UseSerilog((context, config) =>
    config.ReadFrom.Configuration(context.Configuration));

// MVC
builder.Services.AddControllersWithViews();

// App + Infra
builder.Services.AddInfraConfiguration(builder.Configuration);
builder.Services.AddApplication();
builder.Services.AddAutoMapper(typeof(MappingProfile));

// Session
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Identity
builder.Services.AddIdentity<ApplicationUser, ApplicationRole> (options =>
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

// Identity Cookie settings
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(1);
    options.SlidingExpiration = true; 
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// JWT setup
var jwtSection = builder.Configuration.GetSection("Jwt").Get<JwtOptions>();
builder.Services.AddSingleton(jwtSection);
if ( !string.IsNullOrEmpty(jwtSection.SigningKey))
{
    
    Console.WriteLine("✅ JWT settings loaded from appsettings.json");

    // طباعة القيم للتأكد
    var jwtOptions = jwtSection;
    Console.WriteLine($"✅ SigningKey: {jwtOptions?.SigningKey?.Length} chars");
    Console.WriteLine($"✅ Issuer: {jwtOptions?.Issuer}");
    Console.WriteLine($"✅ Audience: {jwtOptions?.Audience}");
    Console.WriteLine($"✅ Duration: {jwtOptions?.DurationInMinutes} minutes");
}
else
{
    Console.WriteLine("❌ JWT section not found or SigningKey is empty in appsettings.json");
    Console.WriteLine("⚠️ Using default JWT settings for development");

    // قيم افتراضية واضحة
    builder.Services.Configure<JwtOptions>(options =>
    {
        options.SigningKey = "Default-Signing-Key-For-Development-Only-32-Chars";
        options.Issuer = "ClinicManagement";
        options.Audience = "ClinicManagement-Users";
        options.DurationInMinutes = 60;
    });
}

builder.Services.AddAuthentication() 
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
    });

// Authorization Policies
        builder.Services.AddAuthorization(options =>
        {
            // Basic Role Policies
            options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
            options.AddPolicy("DoctorOnly", policy => policy.RequireRole("Doctor"));
            options.AddPolicy("PatientOnly", policy => policy.RequireRole("Patient"));
            options.AddPolicy("SecretaryOnly", policy => policy.RequireRole("Secretary"));
            options.AddPolicy("AdminOrDoctor", policy => policy.RequireRole("Admin", "Doctor"));
            options.AddPolicy("StaffOnly", policy => policy.RequireRole("Admin", "Doctor", "Secretary"));

            // Patient Policies
            options.AddPolicy("Patient.ViewAll", policy => policy.RequireRole("Admin", "Doctor", "Secretary"));
            options.AddPolicy("Patient.Create", policy => policy.RequireRole("Admin", "Doctor", "Secretary"));
            options.AddPolicy("Patient.Edit", policy => policy.RequireRole("Admin", "Doctor", "Patient"));
            options.AddPolicy("Patient.ViewProfile", policy => policy.RequireRole("Admin", "Doctor", "Patient", "Secretary"));
            options.AddPolicy("Patient.Delete", policy => policy.RequireRole("Admin"));
            options.AddPolicy("Patient.Manage", policy => policy.RequireRole("Admin", "Doctor", "Secretary"));

            // Appointment Policies
            options.AddPolicy("Appointment.ViewAll", policy => policy.RequireRole("Admin", "Doctor", "Secretary"));
            options.AddPolicy("Appointment.Create", policy => policy.RequireRole("Patient", "Admin", "Doctor", "Secretary"));
            options.AddPolicy("Appointment.ViewMy", policy => policy.RequireAuthenticatedUser());
            options.AddPolicy("Appointment.Edit", policy => policy.RequireRole("Admin", "Doctor", "Secretary"));
            options.AddPolicy("Appointment.Cancel", policy => policy.RequireRole("Patient", "Admin", "Doctor", "Secretary"));
            options.AddPolicy("Appointment.Manage", policy => policy.RequireRole("Admin", "Doctor", "Secretary"));

            // Doctor Policies
            options.AddPolicy("Doctor.ViewAll", policy => policy.RequireAuthenticatedUser());
            options.AddPolicy("Doctor.Create", policy => policy.RequireRole("Admin"));
            options.AddPolicy("Doctor.Edit", policy => policy.RequireRole("Admin", "Doctor"));
            options.AddPolicy("Doctor.ViewProfile", policy => policy.RequireRole("Admin", "Doctor"));
            options.AddPolicy("Doctor.Manage", policy => policy.RequireRole("Admin"));

            // Medical Records Policies
            options.AddPolicy("MedicalRecord.View", policy => policy.RequireRole("Admin", "Doctor", "Patient"));
            options.AddPolicy("MedicalRecord.Create", policy => policy.RequireRole("Doctor", "Admin"));
            options.AddPolicy("MedicalRecord.Edit", policy => policy.RequireRole("Doctor", "Admin"));
            options.AddPolicy("MedicalRecord.Manage", policy => policy.RequireRole("Admin", "Doctor"));

            // General Policies
            options.AddPolicy("SomeOtherPolicy", policy => policy.RequireAuthenticatedUser());
            options.AddPolicy("CanViewReports", policy => policy.RequireRole("Admin", "Doctor"));
            options.AddPolicy("CanManageUsers", policy => policy.RequireRole("Admin"));
            options.AddPolicy("CanAccessAdmin", policy => policy.RequireRole("Admin"));

            // Default Policy
            options.DefaultPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
        });


var app = builder.Build();

// Pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSerilogRequestLogging();

app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

// Routes
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Seed Roles & Claims
using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    string[] roles = { "Admin", "Doctor", "Patient", "Secretary" };

    foreach (var roleName in roles)
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            var role = new ApplicationRole { Name = roleName, NormalizedName = roleName.ToUpper() };
            await roleManager.CreateAsync(role);

            if (roleName == "Admin")
                await roleManager.AddClaimAsync(role, new Claim("Permission", "Patient.ViewAll"));
        }
    }

    var adminUser = await userManager.FindByEmailAsync("admin@gmail.com");
    if (adminUser != null)
    {
        var claims = await userManager.GetClaimsAsync(adminUser);
        if (!claims.Any(c => c.Type == "Permission" && c.Value == "Patient.ViewAll"))
        {
            await userManager.AddClaimAsync(adminUser, new Claim("Permission", "Patient.ViewAll"));
        }
    }

    // Seed Secretary User
    var secretaryUser = await userManager.FindByEmailAsync("secretary@clinic.com");
    if (secretaryUser == null)
    {
        var newSecretary = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = "secretary@clinic.com",
            Email = "secretary@clinic.com",
            firstname = "Jane",
            lastname = "Secretary",
            IsActive = true,
            Gender = "Female",
            NationalId = "SEC-001",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            DOB = DateTime.Today.AddYears(-28),
            EmailConfirmed = true
        };
        
        var createResult = await userManager.CreateAsync(newSecretary, "Secretary@123");
        if (createResult.Succeeded)
        {
            await userManager.AddToRoleAsync(newSecretary, "Secretary");
        }
    }
}

app.Run();
