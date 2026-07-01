using ClinicManagement.Application.Configuration;
using ClinicManagement.Application.Mapping;
using ClinicManagement.Domain.Constants;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Infrastructure.Configuration;
using ClinicManagement.Infrastructure.DbContext;
using ClinicManagement.Infrastructure.Models;
using Microsoft.AspNetCore.Identity;
using Serilog;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

// Serilog
builder.Host.UseSerilog((context, config) =>
    config.ReadFrom.Configuration(context.Configuration));

builder.Services.AddControllersWithViews();

// App + Infra
builder.Services.AddInfraConfiguration(builder.Configuration);
builder.Services.AddApplication(builder.Configuration);
builder.Services.AddAutoMapper(typeof(MappingProfile));

builder.Configuration.AddUserSecrets<Program>();
// Session
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});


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

// JWT setup - options pattern with validation
builder.Services
    .AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection("Jwt"))
    .ValidateDataAnnotations()
    .ValidateOnStart();

var jwtSection = builder.Configuration.GetSection("Jwt").Get<JwtOptions>()
    ?? new JwtOptions();

if (string.IsNullOrEmpty(jwtSection.SigningKey))
{
    Console.WriteLine("❌ JWT SigningKey is not configured.");
    Console.WriteLine("⚠️ Set it via: dotnet user-secrets set \"Jwt:SigningKey\" \"<your-key>\"");
    Console.WriteLine("⚠️ Or env var: Jwt__SigningKey=<your-key>");
}
else
{
    Console.WriteLine("✅ JWT settings loaded");
    Console.WriteLine($"✅ SigningKey: {jwtSection.SigningKey.Length} chars");
    Console.WriteLine($"✅ Issuer: {jwtSection.Issuer}");
    Console.WriteLine($"✅ Audience: {jwtSection.Audience}");
    Console.WriteLine($"✅ Duration: {jwtSection.DurationInMinutes} minutes");
}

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

    string[] roles = { Roles.Admin, Roles.Doctor, Roles.Patient, Roles.Secretary };

    foreach (var roleName in roles)
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            var role = new ApplicationRole { Name = roleName, NormalizedName = roleName.ToUpper() };
            await roleManager.CreateAsync(role);

            if (roleName == Roles.Admin)
                await roleManager.AddClaimAsync(role, new Claim(JwtClaimTypes.Permission, Policies.PatientViewAll));
        }
    }

    var adminUser = await userManager.FindByEmailAsync("admin@gmail.com");
    if (adminUser != null)
    {
        var claims = await userManager.GetClaimsAsync(adminUser);
        if (!claims.Any(c => c.Type == JwtClaimTypes.Permission && c.Value == Policies.PatientViewAll))
        {
            await userManager.AddClaimAsync(adminUser, new Claim(JwtClaimTypes.Permission, Policies.PatientViewAll));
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
            lastname = Roles.Secretary,
            IsActive = true,
            Gender = "Female",
            NationalId = "SEC-001",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            DOB = DateTime.Today.AddYears(-28),
            EmailConfirmed = true
        };
        
        var secretaryPassword = builder.Configuration["Seed:SecretaryPassword"] ?? "Secretary@123";
        var createResult = await userManager.CreateAsync(newSecretary, secretaryPassword);
        if (createResult.Succeeded)
        {
            await userManager.AddToRoleAsync(newSecretary, Roles.Secretary);
        }
    }
}

app.Run();
