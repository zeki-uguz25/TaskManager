using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using TaskManager.App.Db;
using TaskManager.Core.Authorization;
using TaskManager.Core.Exception;
using TaskManager.Core.Interfaces;
using TaskManager.App.Db.Repositories;
using TaskManager.Domain.Interfaces;
using TaskManager.Core.Cache;
using TaskManager.Host.BackgroundServices;

var builder = WebApplication.CreateBuilder(args);

// Serilog
builder.Host.UseSerilog((ctx, lc) => lc.ReadFrom.Configuration(ctx.Configuration));

// DbContext
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// UnitOfWork
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// Background Services
builder.Services.AddHostedService<ExpiredJoinRequestCleanupService>();

// JWT Authentication
var jwtSection = builder.Configuration.GetSection("Jwt");
var secretKey = jwtSection["SecretKey"]!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSection["Issuer"],
            ValidAudience = jwtSection["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey))
        };
    });

builder.Services.AddScoped<IPermissionRepository, TaskManager.App.Db.Repositories.PermissionRepository>();
builder.Services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();
builder.Services.AddAuthorization(options =>
{
    foreach (var permission in AllPermissions.All)
        options.AddPolicy(permission, policy =>
            policy.AddRequirements(new PermissionRequirement(permission)));
});

// Localization
builder.Services.AddLocalization();

// Cache — In-Memory (ekip listesi için)
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<IMemoryCacheService, InMemoryCacheService>();
builder.Services.AddSingleton<ICacheService, InMemoryCacheService>();

// Cache — Redis (performans verisi için)
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration.GetValue<string>("Redis:ConnectionString");
});
builder.Services.AddSingleton<IDistributedCacheService, RedisCacheService>();

// Controllers
builder.Services.AddControllers();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "JWT token giriniz. Örnek: eyJhbGci..."
    });

    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// Register all modules
var modules = new List<IModule>
{
    new TaskManager.Service.Auth.AuthModule(),
    new TaskManager.Service.Teams.TeamsModule(),
    new TaskManager.Service.User.UserModule(),
    new TaskManager.Service.Tasks.TasksModule(),
    new TaskManager.Service.Messaging.MessagingModule(),
    new TaskManager.Service.Support.SupportModule(),
    new TaskManager.Service.Notification.NotificationModule(),
    new TaskManager.Service.Performance.PerformanceModule(),
};

foreach (var module in modules)
    module.RegisterServices(builder.Services, builder.Configuration);

var app = builder.Build();

// Localization middleware — auth'tan önce olmalı
var supportedCultures = new[] { "tr-TR", "en-US" };
var localizationOptions = new RequestLocalizationOptions()
    .SetDefaultCulture("tr-TR")
    .AddSupportedCultures(supportedCultures)
    .AddSupportedUICultures(supportedCultures);

localizationOptions.RequestCultureProviders =
[
    new Microsoft.AspNetCore.Localization.AcceptLanguageHeaderRequestCultureProvider()
];

app.UseRequestLocalization(localizationOptions);

// Middleware
app.UseStaticFiles();
app.UseMiddleware<GlobalErrorHandlingMiddleware>();
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

// Map module endpoints
foreach (var module in modules)
    module.MapEndpoints(app);

app.Run();
