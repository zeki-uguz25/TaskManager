using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TaskManager.App.Db.Repositories;
using TaskManager.Core.Interfaces;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Performance.Controllers;
using TaskManager.Service.Performance.Services;

namespace TaskManager.Service.Performance;

public class PerformanceModule : IModule
{
    public IServiceCollection RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IUserTeamPerformanceRepository, UserTeamPerformanceRepository>();
        services.AddScoped<IPerformanceService, PerformanceService>();
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(PerformanceModule).Assembly));
        return services;
    }

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        return endpoints;
    }
}
