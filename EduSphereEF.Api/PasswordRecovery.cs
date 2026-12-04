using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;
namespace EduSphereEF.Api;
public record RecoveryRequest([Required,EmailAddress,StringLength(200)] string Email);
public record ResetRequest([Required,EmailAddress,StringLength(200)] string Email,[Required,RegularExpression("^[0-9]{6}$")] string Otp,[Required,StringLength(128,MinimumLength=8)] string Password);
public sealed class RecoveryStore {
 internal sealed record Entry(byte[] Digest,DateTimeOffset Expires,DateTimeOffset Sent,int Attempts,string? PasswordHash);
 internal readonly Dictionary<string,Entry> Entries=new();
 internal readonly SemaphoreSlim Gate=new(1,1);
 internal readonly byte[] Key=RandomNumberGenerator.GetBytes(32);
 internal byte[] Digest(string email,string code)=>HMACSHA256.HashData(Key,Encoding.UTF8.GetBytes(email+":"+code));
}
[ApiController,Route("api/auth"),EnableRateLimiting("recovery")]
public class PasswordRecoveryController(AppDb db,RecoveryStore store,IConfiguration config,IPasswordHasher<Account> hasher,ILogger<PasswordRecoveryController> log):ControllerBase {
 [HttpPost("forgot-password")]
 public async Task<IActionResult> RequestCode(RecoveryRequest request){
  var email=request.Email.Trim().ToLowerInvariant();
  var generic=new {message="If the account exists, a reset code will be sent."};
  await store.Gate.WaitAsync();
  try {
   var now=DateTimeOffset.UtcNow;
   foreach(var k in store.Entries.Where(x=>x.Value.Expires<=now).Select(x=>x.Key).ToArray())store.Entries.Remove(k);
   if(store.Entries.TryGetValue(email,out var old)&&now-old.Sent<TimeSpan.FromSeconds(60))return Ok(generic);
   if(store.Entries.Count>=1000&&!store.Entries.ContainsKey(email))return StatusCode(429,new{message="Try again later."});
   var account=await db.Accounts.AsNoTracking().SingleOrDefaultAsync(a=>a.Email==email);
   var code=RandomNumberGenerator.GetInt32(0,1000000).ToString("D6");
   store.Entries[email]=new(store.Digest(email,code),now.AddMinutes(10),now,0,account?.PasswordHash);
   if(account!=null){
    try {
     var host=config["Smtp:Host"]??throw new InvalidOperationException();
     var user=config["Smtp:Username"]??throw new InvalidOperationException();
     var password=config["Smtp:Password"]??throw new InvalidOperationException();
     using var smtp=new SmtpClient(host,int.Parse(config["Smtp:Port"]??"587")){EnableSsl=true,UseDefaultCredentials=false,Credentials=new NetworkCredential(user,password)};
     using var mail=new MailMessage(config["Smtp:From"]??user,account.Email,"EduSphere password reset",$"Your EduSphere reset code is {code}. It expires in 10 minutes. If you did not request this, ignore this message.");
     using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(15));
     await smtp.SendMailAsync(mail,timeout.Token);
    } catch(Exception ex){store.Entries[email]=store.Entries[email] with {PasswordHash=null};log.LogWarning("Password recovery email delivery failed ({Type}).",ex.GetType().Name);}
   }
   return Ok(generic);
  } finally {store.Gate.Release();}
 }
 [HttpPost("reset-password")]
 public async Task<IActionResult> Reset(ResetRequest request){
  var email=request.Email.Trim().ToLowerInvariant();
  await store.Gate.WaitAsync();
  try {
   var invalid=new {message="Invalid or expired code. Request a new code if needed."};
   if(!store.Entries.TryGetValue(email,out var entry)||entry.Expires<=DateTimeOffset.UtcNow||entry.Attempts>=5)return BadRequest(invalid);
   store.Entries[email]=entry with {Attempts=entry.Attempts+1};
   if(!CryptographicOperations.FixedTimeEquals(entry.Digest,store.Digest(email,request.Otp))||entry.PasswordHash==null)return BadRequest(invalid);
   var account=await db.Accounts.SingleOrDefaultAsync(a=>a.Email==email);
   if(account==null||account.PasswordHash!=entry.PasswordHash)return BadRequest(invalid);
   account.PasswordHash=hasher.HashPassword(account,request.Password);
   await db.SaveChangesAsync();store.Entries.Remove(email);
   return Ok(new{message="Password updated. Please sign in."});
  } finally {store.Gate.Release();}
 }
}
