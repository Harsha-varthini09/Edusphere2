using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
namespace EduSphereEF.Api;
[ApiController,Route("api/auth")]
public class AuthController(AppDb db, IConfiguration config, IPasswordHasher<Account> hasher):ControllerBase {
 [HttpPost("register")] public async Task<IActionResult> Register(RegisterRequest x){if(x.Designation is not ("Teacher" or "Student")||x.DateOfBirth==default||x.DateOfBirth.Date>DateTime.UtcNow.Date||string.IsNullOrWhiteSpace(x.Name))return BadRequest(new{message="Invalid registration"});var email=x.Email.Trim().ToLowerInvariant();if(await db.Accounts.AnyAsync(a=>a.Email==email))return Conflict(new{message="Email already registered"});var a=new Account{Name=x.Name.Trim(),Email=email,Designation=x.Designation,DateOfBirth=x.DateOfBirth};a.PasswordHash=hasher.HashPassword(a,x.Password);db.Accounts.Add(a);await db.SaveChangesAsync();return StatusCode(201,new{a.Id,a.Name,a.Email,a.Designation});}
 [HttpPost("login")] public async Task<IActionResult> Login(LoginRequest x){var a=await db.Accounts.SingleOrDefaultAsync(a=>a.Email==x.Email.Trim().ToLowerInvariant());if(a==null||hasher.VerifyHashedPassword(a,a.PasswordHash,x.Password)==PasswordVerificationResult.Failed)return Unauthorized(new{message="Invalid credentials"});var claims=new[]{new Claim(ClaimTypes.NameIdentifier,a.Id.ToString()),new Claim(ClaimTypes.Name,a.Name),new Claim(ClaimTypes.Role,a.Designation)};var key=new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));var token=new JwtSecurityToken("EduSphereEF","EduSphereEF",claims,expires:DateTime.UtcNow.AddHours(1),signingCredentials:new SigningCredentials(key,SecurityAlgorithms.HmacSha256));return Ok(new{token=new JwtSecurityTokenHandler().WriteToken(token),a.Name,role=a.Designation});}
}
[ApiController,Route("api/courses"),Authorize(Roles="Teacher,Student")]
public class CoursesController(CourseService service):ControllerBase {
 [HttpGet] public async Task<IActionResult> All()=>Ok(await service.All());
 [HttpGet("{id:int}")] public async Task<IActionResult> Find(int id)=>Ok(await service.Find(id));
 [HttpPost,Authorize(Roles="Teacher")] public async Task<IActionResult> Create(CourseRequest x){var c=await service.Create(x,int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!));return CreatedAtAction(nameof(Find),new{id=c.Id},c);}
 [HttpPut("{id:int}"),Authorize(Roles="Teacher")] public async Task<IActionResult> Update(int id,CourseRequest x)=>Ok(await service.Update(id,x));
 [HttpDelete("{id:int}"),Authorize(Roles="Teacher")] public async Task<IActionResult> Delete(int id){await service.Delete(id);return NoContent();}
}
