using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TaskManager.App.Db.Repositories;
using TaskManager.Core.Authentication.Token;
using TaskManager.Core.Authorization;
using TaskManager.Core.Interfaces;
using TaskManager.Core.Validation;
using TaskManager.Domain.Interfaces;

namespace TaskManager.Service.Auth;

public class AuthModule : IModule
{
    public IServiceCollection RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(AuthModule).Assembly);
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        });

        services.AddValidatorsFromAssembly(typeof(AuthModule).Assembly);

        services.AddScoped<IUserRepository,         UserRepository>();
        services.AddScoped<IUserRoleRepository,     UserRoleRepository>();
        services.AddScoped<IRoleRepository,         RoleRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();

        services.AddScoped<ITokenService, TokenService>();

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();

        return services;
    }

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapControllers();
        return endpoints;
    }
}
