using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using EduSphereEF.Api;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
var b=WebApplication.CreateBuilder(args);
b.Services.AddDbContext<AppDb>(o=>o.UseSqlServer(b.Configuration.GetConnectionString("DefaultConnection")));
b.Services.AddScoped<ICourseRepository,CourseRepository>();b.Services.AddScoped<CourseService>();b.Services.AddScoped<IPasswordHasher<Account>,PasswordHasher<Account>>();
var key=b.Configuration["Jwt:Key"]??throw new InvalidOperationException("Set Jwt:Key using user secrets first");
b.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o=>o.TokenValidationParameters=new TokenValidationParameters{ValidateIssuer=true,ValidIssuer="EduSphereEF",ValidateAudience=true,ValidAudience="EduSphereEF",ValidateLifetime=true,ValidateIssuerSigningKey=true,IssuerSigningKey=new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key))});
b.Services.AddAuthorization();b.Services.AddControllers();b.Services.AddEndpointsApiExplorer();b.Services.AddSwaggerGen();
b.Services.AddSingleton<RecoveryStore>();
b.Services.AddRateLimiter(o=>{o.RejectionStatusCode=429;o.AddPolicy("recovery",ctx=>RateLimitPartition.GetFixedWindowLimiter(ctx.Connection.RemoteIpAddress?.ToString()??"unknown",_=>new FixedWindowRateLimiterOptions{PermitLimit=20,Window=TimeSpan.FromMinutes(10),QueueLimit=0}));});
var app=b.Build();app.UseHttpsRedirection();app.UseDefaultFiles();app.UseStaticFiles();if(app.Environment.IsDevelopment()){app.UseSwagger();app.UseSwaggerUI();}
app.Use(async(ctx,next)=>{try{await next();}catch(Exception ex) when(ex is ArgumentException or KeyNotFoundException or DbUpdateException){if(ctx.Response.HasStarted)throw;ctx.Response.StatusCode=ex is ArgumentException?400:ex is KeyNotFoundException?404:409;await ctx.Response.WriteAsJsonAsync(new{message=ex is DbUpdateException?"Database constraint rejected the change":ex.Message});}});
app.UseRouting();app.UseRateLimiter();app.UseAuthentication();app.UseAuthorization();app.MapControllers();app.Run();
