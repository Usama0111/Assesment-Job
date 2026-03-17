using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using System.Text;
using DotNet_Starter_Template.Data;
using DotNet_Starter_Template.Models.Entities;
using DotNet_Starter_Template.Repositories.Implementations;
using DotNet_Starter_Template.Repositories.Interfaces;
using DotNet_Starter_Template.Services.Implementations;
using DotNet_Starter_Template.Services.Interfaces;
using DotNet_Starter_Template.Middleware;

public partial class Program
{
    public static void Main(string[] args)
    {
        // Configure Serilog
        Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(new ConfigurationBuilder()
                .AddJsonFile("appsettings.json")
                .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"}.json", optional: true)
                .Build())
            .CreateLogger();

        try
        {
            Log.Information("Starting web application");

            CreateHostBuilder(args)
                .Build()
                .Run();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Application terminated unexpectedly");
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }

    public static IHostBuilder CreateHostBuilder(string[] args) =>
        Host.CreateDefaultBuilder(args)
            .UseSerilog() // Serilog already configured in Main
            .ConfigureWebHostDefaults(webBuilder =>
            {
                webBuilder.ConfigureServices((context, services) =>
                {
                    IConfiguration configuration = context.Configuration;

                    // MVC controllers
                    services.AddControllers();

                    // CORS
                    services.AddCors(options =>
                    {
                        options.AddPolicy("AllowAll", policy =>
                        {
                            policy.AllowAnyOrigin()
                                  .AllowAnyMethod()
                                  .AllowAnyHeader();
                        });
                    });

                    // Entity Framework
                    services.AddDbContext<ApplicationDbContext>(options =>
                        options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

                    // Identity
                    services.AddIdentity<User, Role>(options =>
                    {
                        options.Password.RequireDigit = true;
                        options.Password.RequireLowercase = true;
                        options.Password.RequireNonAlphanumeric = true;
                        options.Password.RequireUppercase = true;
                        options.Password.RequiredLength = 8;
                        options.Password.RequiredUniqueChars = 1;

                        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                        options.Lockout.MaxFailedAccessAttempts = 5;
                        options.Lockout.AllowedForNewUsers = true;

                        options.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";
                        options.User.RequireUniqueEmail = true;
                    })
                    .AddEntityFrameworkStores<ApplicationDbContext>()
                    .AddDefaultTokenProviders();

                    // JWT Authentication
                    var jwtSettings = configuration.GetSection("JwtSettings");
                    var secretKey = jwtSettings["SecretKey"] ?? "YourSuperSecretKeyThatIsAtLeast32CharactersLong!";
                    var issuer = jwtSettings["Issuer"] ?? "DotNetStarterTemplate";
                    var audience = jwtSettings["Audience"] ?? "DotNetStarterTemplate";

                    services.AddAuthentication(options =>
                    {
                        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                    })
                    .AddJwtBearer(options =>
                    {
                        options.TokenValidationParameters = new TokenValidationParameters
                        {
                            ValidateIssuer = true,
                            ValidateAudience = true,
                            ValidateLifetime = true,
                            ValidateIssuerSigningKey = true,
                            ValidIssuer = issuer,
                            ValidAudience = audience,
                            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
                            ClockSkew = TimeSpan.Zero
                        };
                    });

                    // Repositories
                    services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
                    services.AddScoped<IUserRepository, UserRepository>();
                    services.AddScoped<IRoleRepository, RoleRepository>();
                    services.AddScoped<IPermissionRepository, PermissionRepository>();
                    services.AddScoped<IUserRoleRepository, UserRoleRepository>();
                    services.AddScoped<IRolePermissionRepository, RolePermissionRepository>();

                    // Services
                    services.AddScoped<IAuthService, AuthService>();
                    services.AddScoped<IRoleService, RoleService>();
                    services.AddScoped<IPermissionService, PermissionService>();
                    services.AddScoped<IUserService, UserService>();

                    // Monetization services
                    services.AddScoped<IMonetizationCustomerResolver, MonetizationCustomerResolver>();
                    services.AddScoped<IRateLimitService, RateLimitService>();
                    services.AddScoped<IApiUsageLogger, ApiUsageLogger>();
                    services.AddHostedService<MonthlyUsageAggregator>();

                    // AutoMapper
                    services.AddAutoMapper(typeof(Program));

                    // Health Checks
                    services.AddHealthChecks();

                    // Swagger
                    services.AddEndpointsApiExplorer();
                    services.AddSwaggerGen(c =>
                    {
                        c.SwaggerDoc("v1", new() { Title = "DotNet Starter Template API", Version = "v1" });

                        c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                        {
                            Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
                            Name = "Authorization",
                            In = Microsoft.OpenApi.Models.ParameterLocation.Header,
                            Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
                            Scheme = "Bearer"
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
                });

                webBuilder.Configure((context, app) =>
                {
                    var env = context.HostingEnvironment;

                    if (env.IsDevelopment())
                    {
                        app.UseSwagger();
                        app.UseSwaggerUI();
                    }

                    // Middleware order
                    app.UseMiddleware<ErrorHandlingMiddleware>();
                    app.UseMiddleware<RequestLoggingMiddleware>();
                    app.UseMiddleware<MonetizationGatewayMiddleware>();

                    app.UseCors("AllowAll");

                    app.UseHttpsRedirection();

                    app.UseRouting();

                    app.UseAuthentication();
                    app.UseAuthorization();

                    app.UseEndpoints(endpoints =>
                    {
                        endpoints.MapControllers();
                        endpoints.MapHealthChecks("/health");
                    });

                    // Ensure database is migrated
                    using (var scope = app.ApplicationServices.CreateScope())
                    {
                        var contextDb = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                        try
                        {
                            contextDb.Database.Migrate();
                        }
                        catch (Exception ex)
                        {
                            Log.Warning(ex, "Database migration failed, trying to ensure database exists");
                            contextDb.Database.EnsureCreated();
                        }
                    }
                });
            });
}
