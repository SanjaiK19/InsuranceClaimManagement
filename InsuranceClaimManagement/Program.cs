using InsuranceClaimManagement.Authorization;
using InsuranceClaimManagement.Data;
using InsuranceClaimManagement.Models;
using InsuranceClaimManagement.Services;
using InsuranceClaimManagement.Services.Interfaces;
using InsuranceClaimManagementSystem.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);


// ==========================================
// 1. Database Configuration
// ==========================================

var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "DefaultConnection not found.");

builder.Services.AddDbContext<ApplicationDbContext>(
    options => options.UseSqlServer(connectionString));


// ==========================================
// 2. ASP.NET Core Identity Configuration
// ==========================================

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(
    options =>
    {
        // User settings

        options.User.RequireUniqueEmail = true;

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

        // Email confirmation settings

        options.SignIn.RequireConfirmedAccount =
            !builder.Environment.IsDevelopment();
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();


// ==========================================
// 3. Authentication Cookie Configuration
// ==========================================

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "ClaimSphere.Auth";

    options.Cookie.HttpOnly = true;

    options.Cookie.SecurePolicy =
        CookieSecurePolicy.Always;

    options.Cookie.SameSite = SameSiteMode.Lax;

    options.LoginPath = "/Account/Login";

    options.LogoutPath = "/Account/Logout";

    options.AccessDeniedPath = "/Account/AccessDenied";

    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);

    options.SlidingExpiration = true;

    // Validate inactive or deleted user accounts.

    options.Events.OnValidatePrincipal = async context =>
    {
        // Preserve Identity's security stamp validation.

        await SecurityStampValidator
            .ValidatePrincipalAsync(context);

        if (context.Principal?.Identity?.IsAuthenticated
            != true)
        {
            return;
        }

        var userManager = context.HttpContext
            .RequestServices
            .GetRequiredService<UserManager<ApplicationUser>>();

        var user = await userManager
            .GetUserAsync(context.Principal);

        if (user == null || !user.IsActive)
        {
            context.RejectPrincipal();

            await context.HttpContext.SignOutAsync(
                IdentityConstants.ApplicationScheme);
        }
    };
});

builder.Services.Configure<SecurityStampValidatorOptions>(
    options =>
    {
        options.ValidationInterval =
            TimeSpan.FromMinutes(5);
    });


// ==========================================
// 4. Authorization Configuration
// ==========================================

builder.Services.AddAuthorization(options =>
{
    // Require authentication unless an endpoint
    // explicitly allows anonymous access.

    options.FallbackPolicy =
        new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .Build();
});


// ==========================================
// 5. MVC Configuration
// ==========================================

builder.Services.AddControllersWithViews();


// ==========================================
// 6. JWT and Swagger
// ==========================================

// JWT Bearer and Swagger will be added in Step 5.
builder.Services.AddProjectJwtAuthentication(
    builder.Environment);


// ==========================================
// 7. Swagger / OpenAPI Configuration
// ==========================================

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "ClaimSphere Insurance API",
        Version = "v1",
        Description =
            "REST API for Insurance Claim Management System"
    });

    // Include only REST API endpoints in Swagger.

    options.DocInclusionPredicate(
        (documentName, apiDescription) =>
            apiDescription.RelativePath?
                .StartsWith(
                    "api/",
                    StringComparison.OrdinalIgnoreCase)
            == true);

    // Configure JWT Bearer authentication.

    options.AddSecurityDefinition(
        "Bearer",
        new OpenApiSecurityScheme
        {
            Name = "Authorization",

            Type = SecuritySchemeType.Http,

            Scheme = "bearer",

            BearerFormat = "JWT",

            In = ParameterLocation.Header,

            Description =
                "Enter your JWT access token. " +
                "Do not include the Bearer prefix."
        });

    options.AddSecurityRequirement(
        new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                },
                Array.Empty<string>()
            }
        });
});

// ==========================================
// Business Service Dependency Injection
// ==========================================

builder.Services.AddScoped<
    IPolicyTypeService, PolicyTypeService>();

builder.Services.AddScoped<
    IPolicyService, PolicyService>();

builder.Services.AddScoped<
    IUserService, UserService>();

builder.Services.AddScoped<
    IDocumentStorageService,
    LocalDocumentStorageService>();

builder.Services.AddScoped<
    IClaimService, ClaimService>();

builder.Services.AddScoped<
    IReviewService, ReviewService>();

builder.Services.AddScoped<
    IReportService, ReportService>();

// ==========================================
// 8. Build Application
// ==========================================

var app = builder.Build();


// ==========================================
// 9. Seed Roles and Initial Accounts
// ==========================================

using (var scope = app.Services.CreateScope())
{
    await DbInitializer.SeedAsync(
        scope.ServiceProvider);
}


// ==========================================
// 10. Exception Handling
// ==========================================

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/swagger/v1/swagger.json",
            "ClaimSphere API v1");

        options.RoutePrefix = "swagger";

        options.DocumentTitle =
            "ClaimSphere API Documentation";
    });
}
else
{
    app.UseExceptionHandler("/Errors/Unexpected");

    app.UseStatusCodePagesWithReExecute(
        "/Errors/Status/{0}");

    if (!app.Environment.IsDevelopment())
    {
        app.UseHsts();
    }
}

// ==========================================
// 11. Middleware Configuration
// ==========================================

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();

app.UseAuthorization();


// ==========================================
// 12. API Controller Routes
// ==========================================

app.MapControllers();


// ==========================================
// 13. MVC Controller Routes
// ==========================================

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");


// ==========================================
// 14. Start Application
// ==========================================

app.Run();