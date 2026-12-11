using InsuranceClaimManagement.Data;
using InsuranceClaimManagement.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

var host = new HostBuilder().ConfigureFunctionsWorkerDefaults()
    .UseSerilog((context, services, configuration) =>
    {
        configuration
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext()
            .WriteTo.Console();
    }) 
    .ConfigureServices((context, services) =>
    {
        var connection = context.Configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Configure ConnectionStrings__DefaultConnection.");
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connection));
        if (!string.Equals(context.Configuration["Storage:Provider"], "AzureBlob", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Function requires AzureBlob storage.");
        services.AddClaimDocumentStorage(context.Configuration);
        services.AddScoped<ClaimSubmissionProcessor>();
    }).Build();
host.Run();
