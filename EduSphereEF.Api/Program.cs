using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.OpenApi.Models;
using EduSphereEF.Api;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var b = WebApplication.CreateBuilder(args);

// Database configuration
b.Services.AddDbContext<AppDb>(o =>
    o.UseSqlServer(
        b.Configuration.GetConnectionString("DefaultConnection")));

// Repository and service registration
b.Services.AddScoped<ICourseRepository, CourseRepository>();
b.Services.AddScoped<CourseService>();

b.Services.AddScoped<
    IPasswordHasher<Account>,
    PasswordHasher<Account>>();

// JWT authentication
var key = b.Configuration["Jwt:Key"] ??
    throw new InvalidOperationException(
        "Set Jwt:Key using user secrets first");

b.Services.AddAuthentication(
    JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "EduSphereEF",

            ValidateAudience = true,
            ValidAudience = "EduSphereEF",

            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(key))
        });

b.Services.AddAuthorization();
b.Services.AddControllers();
b.Services.AddEndpointsApiExplorer();

// Swagger JWT authorization configuration
b.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "EduSphereEF.Api",
        Version = "v1"
    });

    options.AddSecurityDefinition("Bearer",
        new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Enter your JWT token"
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

// Password recovery
b.Services.AddSingleton<RecoveryStore>();

// Rate limiting
b.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;

    o.AddPolicy("recovery", ctx =>
        RateLimitPartition.GetFixedWindowLimiter(
            ctx.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0
            }));
});

var app = b.Build();

// HTTPS and frontend static files
app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles();

// Swagger
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Global exception handling
app.Use(async (ctx, next) =>
{
    try
    {
        await next();
    }
    catch (Exception ex)
        when (ex is ArgumentException
            or KeyNotFoundException
            or DbUpdateException)
    {
        if (ctx.Response.HasStarted)
            throw;

        ctx.Response.StatusCode =
            ex is ArgumentException ? 400 :
            ex is KeyNotFoundException ? 404 : 409;

        await ctx.Response.WriteAsJsonAsync(new
        {
            message = ex is DbUpdateException
                ? "Database constraint rejected the change"
                : ex.Message
        });
    }
});

// Middleware configuration
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();