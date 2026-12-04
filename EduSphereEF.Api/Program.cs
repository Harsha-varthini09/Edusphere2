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
var app=b.Build();app.UseHttpsRedirection();app.UseDefaultFiles();app.UseStaticFiles();if(app.Environment.IsDevelopment()){app.UseSwagger();app.UseSwaggerUI();}
app.Use(async(ctx,next)=>{try{await next();}catch(Exception ex) when(ex is ArgumentException or KeyNotFoundException or DbUpdateException){if(ctx.Response.HasStarted)throw;ctx.Response.StatusCode=ex is ArgumentException?400:ex is KeyNotFoundException?404:409;await ctx.Response.WriteAsJsonAsync(new{message=ex is DbUpdateException?"Database constraint rejected the change":ex.Message});}});
app.UseAuthentication();app.UseAuthorization();app.MapControllers();app.Run();
