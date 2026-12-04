using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
namespace EduSphereEF.Api;
public class DesignTimeFactory : IDesignTimeDbContextFactory<AppDb> {
 public AppDb CreateDbContext(string[] args) {
 var folder=Directory.Exists(Path.Combine(Directory.GetCurrentDirectory(),"EduSphereEF.Api"))?Path.Combine(Directory.GetCurrentDirectory(),"EduSphereEF.Api"):Directory.GetCurrentDirectory();
 var config=new ConfigurationBuilder().SetBasePath(folder).AddJsonFile("appsettings.json").AddUserSecrets<DesignTimeFactory>(optional:true).AddEnvironmentVariables().Build();
 return new AppDb(new DbContextOptionsBuilder<AppDb>().UseSqlServer(config.GetConnectionString("DefaultConnection")).Options);
 }
}
