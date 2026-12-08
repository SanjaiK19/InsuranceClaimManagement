using InsuranceClaimManagement.Constants;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using ApplicationUser =
    InsuranceClaimManagement.Models.ApplicationUser;

namespace InsuranceClaimManagement.Authorization
{
    public static class JwtAuthenticationExtensions
    {
        public static IServiceCollection AddProjectJwtAuthentication(
            this IServiceCollection services,
            IWebHostEnvironment environment)
        {
            bool isDevelopment = environment.IsDevelopment();

            services.AddAuthentication()
                .AddJwtBearer(
                    JwtBearerDefaults.AuthenticationScheme,
                    options =>
                    {
                        options.MapInboundClaims = false;

                        options.RequireHttpsMetadata = true;

                        options.SaveToken = false;

                        options.IncludeErrorDetails = isDevelopment;

                        // JWT validation rules

                        options.TokenValidationParameters
                            .ValidateIssuer = true;

                        options.TokenValidationParameters
                            .ValidateAudience = true;

                        options.TokenValidationParameters
                            .ValidateLifetime = true;

                        options.TokenValidationParameters
                            .ValidateIssuerSigningKey = true;

                        options.TokenValidationParameters
                            .RequireSignedTokens = true;

                        options.TokenValidationParameters
                            .RequireExpirationTime = true;

                        options.TokenValidationParameters
                            .ClockSkew = TimeSpan.FromSeconds(30);

                        // Local development issuer and audience

                        if (isDevelopment)
                        {
                            options.TokenValidationParameters
                                .ValidIssuer = "dotnet-user-jwts";

                            options.TokenValidationParameters
                                .ValidIssuers = null;

                            options.TokenValidationParameters
                                .ValidAudience = "claimsphere-api";

                            options.TokenValidationParameters
                                .ValidAudiences = null;

                            options.TokenValidationParameters
                                .ValidAlgorithms = new[]
                                {
                                    SecurityAlgorithms.HmacSha256
                                };
                        }

                        // JWT authentication events

                        options.Events = new JwtBearerEvents
                        {
                            OnMessageReceived = context =>
                            {
                                // Never accept development JWTs
                                // in a deployed production environment.

                                if (!isDevelopment)
                                {
                                    context.Fail(
                                        "Production JWT authentication " +
                                        "has not been configured.");
                                }

                                return Task.CompletedTask;
                            },

                            OnTokenValidated = async context =>
                            {
                                // Read our custom user ID claim.

                                var userId = context.Principal?
                                    .FindFirst("uid")?.Value;

                                if (string.IsNullOrWhiteSpace(userId))
                                {
                                    context.Fail(
                                        "User identifier is missing.");

                                    return;
                                }

                                // Resolve Identity UserManager.

                                var userManager = context.HttpContext
                                    .RequestServices
                                    .GetRequiredService<
                                        UserManager<ApplicationUser>>();

                                // Retrieve actual database account.

                                var user = await userManager
                                    .FindByIdAsync(userId);

                                if (user == null || !user.IsActive)
                                {
                                    context.Fail(
                                        "User account is unavailable.");

                                    return;
                                }

                                // Check account lockout.

                                if (await userManager
                                    .IsLockedOutAsync(user))
                                {
                                    context.Fail(
                                        "User account is locked.");

                                    return;
                                }

                                // Retrieve actual database roles.

                                var roles = await userManager
                                    .GetRolesAsync(user);

                                var allowedRoles = roles
                                    .Where(role =>
                                        role == RolesNames.Admin ||
                                        role == RolesNames.Policyholder ||
                                        role == RolesNames.Reviewer)
                                    .ToList();

                                if (allowedRoles.Count == 0)
                                {
                                    context.Fail(
                                        "No application role assigned.");

                                    return;
                                }

                                // Create trusted application claims.

                                var claims = new List<Claim>
                                {
                                    new Claim(
                                        ClaimTypes.NameIdentifier,
                                        user.Id),

                                    new Claim(
                                        ClaimTypes.Name,
                                        user.UserName ?? string.Empty),

                                    new Claim(
                                        ClaimTypes.Email,
                                        user.Email ?? string.Empty),

                                    new Claim(
                                        "full_name",
                                        user.FullName)
                                };

                                foreach (var role in allowedRoles)
                                {
                                    claims.Add(
                                        new Claim(
                                            ClaimTypes.Role,
                                            role));
                                }

                                // Replace token claims with trusted
                                // application identity and roles.

                                var identity = new ClaimsIdentity(
                                    claims,
                                    JwtBearerDefaults
                                        .AuthenticationScheme,
                                    ClaimTypes.Name,
                                    ClaimTypes.Role);

                                context.Principal =
                                    new ClaimsPrincipal(identity);
                            }
                        };
                    });

            return services;
        }
    }
}