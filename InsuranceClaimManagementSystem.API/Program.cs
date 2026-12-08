using InsuranceClaimManagement;
using InsuranceClaimManagement.Authorization;
using InsuranceClaimManagement.Data;
using InsuranceClaimManagement.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Controllers

builder.Services.AddControllers();

// Shared business and database services

builder.Services.AddClaimSphereServices(
    builder.Configuration);


// Identity user and role management

builder.Services
    .AddIdentityCore<ApplicationUser>()
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager();

// JWT authentication

builder.Services.AddAuthentication(
    JwtBearerDefaults.AuthenticationScheme);

builder.Services.AddProjectJwtAuthentication(
    builder.Environment);

// Authorization

builder.Services.AddAuthorization();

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

// Error responses

builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();

app.UseStatusCodePages();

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
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();