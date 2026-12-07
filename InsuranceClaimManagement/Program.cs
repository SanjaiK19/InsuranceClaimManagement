using InsuranceClaimManagement.Data;
using InsuranceClaimManagement.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);


// ========================================
// 1. Configure Database Connection
// ========================================

var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(
    options => options.UseSqlServer(connectionString));


// ========================================
// 2. Configure ASP.NET Core Identity
// ========================================

builder.Services
    .AddDefaultIdentity<ApplicationUser>(options =>
    {
        // Email settings

        options.User.RequireUniqueEmail = true;

        // Allow local development without email confirmation.
        // Require confirmation outside Development.

        options.SignIn.RequireConfirmedAccount =
            !builder.Environment.IsDevelopment();


        // Password settings

        options.Password.RequiredLength = 8;

        options.Password.RequireDigit = true;

        options.Password.RequireLowercase = true;

        options.Password.RequireUppercase = true;

        options.Password.RequireNonAlphanumeric = true;


        // Account lockout settings

        options.Lockout.DefaultLockoutTimeSpan =
            TimeSpan.FromMinutes(5);

        options.Lockout.MaxFailedAccessAttempts = 5;

        options.Lockout.AllowedForNewUsers = true;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();


// ========================================
// 3. Configure MVC and Razor Pages
// ========================================

builder.Services.AddControllersWithViews();

builder.Services.AddRazorPages();


// ========================================
// 4. Configure Authorization
// ========================================

builder.Services.AddAuthorization();


// ========================================
// 5. JWT and Web API Configuration
// ========================================

// JWT Bearer authentication and Swagger
// will be configured in Step 5.


// ========================================
// 6. Build Application
// ========================================

var app = builder.Build();


// ========================================
// 7. Configure Middleware
// ========================================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");

    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();

app.UseAuthorization();


// ========================================
// 8. Configure API Controller Routes
// ========================================

app.MapControllers();


// ========================================
// 9. Configure MVC Controller Routes
// ========================================

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");


// ========================================
// 10. Configure Identity Razor Pages
// ========================================

app.MapRazorPages();


// ========================================
// 11. Start Application
// ========================================

app.Run();