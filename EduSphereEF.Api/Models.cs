using System.ComponentModel.DataAnnotations;
namespace EduSphereEF.Api;
public class Account { public int Id {get;set;} [MaxLength(100)] public string Name {get;set;}=""; public DateTime DateOfBirth {get;set;} [MaxLength(10)] public string Designation {get;set;}=""; [MaxLength(200)] public string Email {get;set;}=""; public string PasswordHash {get;set;}=""; }
public class Course { public int Id {get;set;} [MaxLength(20)] public string Code {get;set;}=""; [MaxLength(150)] public string Title {get;set;}=""; [MaxLength(1000)] public string Description {get;set;}=""; public int Credits {get;set;} public int TeacherId {get;set;} }
public record RegisterRequest([Required,StringLength(100,MinimumLength=2)] string Name, DateTime DateOfBirth,[Required] string Designation,[Required,EmailAddress,StringLength(200)] string Email,[Required,MinLength(8)] string Password);
public record LoginRequest([Required,EmailAddress] string Email,[Required] string Password);
public record CourseRequest([Required,StringLength(20)] string Code,[Required,StringLength(150)] string Title,[StringLength(1000)] string? Description,[Range(1,10)] int Credits);
