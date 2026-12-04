using Microsoft.EntityFrameworkCore;
namespace EduSphereEF.Api;
public class AppDb(DbContextOptions<AppDb> options):DbContext(options) {
 public DbSet<Account> Accounts=>Set<Account>(); public DbSet<Course> Courses=>Set<Course>();
 protected override void OnModelCreating(ModelBuilder b){ b.Entity<Account>().HasIndex(x=>x.Email).IsUnique(); b.Entity<Course>().HasIndex(x=>x.Code).IsUnique(); b.Entity<Course>().HasOne<Account>().WithMany().HasForeignKey(x=>x.TeacherId).OnDelete(DeleteBehavior.Restrict); b.Entity<Course>().ToTable("Courses",t=>t.HasCheckConstraint("CK_Credits","[Credits] BETWEEN 1 AND 10")); }
}
public interface ICourseRepository { Task<List<Course>> All(); Task<Course?> Find(int id); Task Add(Course c); Task Save(Course c); Task Remove(Course c); }
public class CourseRepository(AppDb db):ICourseRepository { public Task<List<Course>> All()=>db.Courses.AsNoTracking().OrderBy(x=>x.Id).ToListAsync(); public Task<Course?> Find(int id)=>db.Courses.FirstOrDefaultAsync(x=>x.Id==id); public async Task Add(Course c){db.Courses.Add(c);await db.SaveChangesAsync();} public async Task Save(Course c){db.Courses.Update(c);await db.SaveChangesAsync();} public async Task Remove(Course c){db.Courses.Remove(c);await db.SaveChangesAsync();} }
public class CourseService(ICourseRepository repo){
 public Task<List<Course>> All()=>repo.All(); public async Task<Course> Find(int id)=>await repo.Find(id)??throw new KeyNotFoundException("Course not found");
 static void Apply(Course c,CourseRequest? x){if(x==null||string.IsNullOrWhiteSpace(x.Code)||string.IsNullOrWhiteSpace(x.Title)||x.Code.Length>20||x.Title.Length>150||x.Credits<1||x.Credits>10||(x.Description?.Length??0)>1000)throw new ArgumentException("Invalid course"); c.Code=x.Code.Trim().ToUpperInvariant();c.Title=x.Title.Trim();c.Description=x.Description?.Trim()??"";c.Credits=x.Credits;}
 public async Task<Course> Create(CourseRequest? x,int teacher){var c=new Course{TeacherId=teacher};Apply(c,x);await repo.Add(c);return c;}
 public async Task<Course> Update(int id,CourseRequest? x){var c=await Find(id);Apply(c,x);await repo.Save(c);return c;}
 public async Task Delete(int id){await repo.Remove(await Find(id));}
}
