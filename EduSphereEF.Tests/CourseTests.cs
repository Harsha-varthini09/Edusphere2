using EduSphereEF.Api;
using Moq;
public class CourseTests {
 readonly Mock<ICourseRepository> repo=new(); static CourseRequest Valid()=>new("cs1","Algorithms","Intro",3);
 [Fact] public async Task Create(){var s=new CourseService(repo.Object);var c=await s.Create(Valid(),1);Assert.Equal("CS1",c.Code);repo.Verify(r=>r.Add(It.IsAny<Course>()),Times.Once);}
 [Fact] public async Task Read(){repo.Setup(r=>r.Find(1)).ReturnsAsync(new Course{Id=1});Assert.Equal(1,(await new CourseService(repo.Object).Find(1)).Id);}
 [Fact] public async Task Update(){repo.Setup(r=>r.Find(1)).ReturnsAsync(new Course{Id=1});Assert.Equal("Algorithms",(await new CourseService(repo.Object).Update(1,Valid())).Title);repo.Verify(r=>r.Save(It.IsAny<Course>()),Times.Once);}
 [Fact] public async Task Delete(){repo.Setup(r=>r.Find(1)).ReturnsAsync(new Course{Id=1});await new CourseService(repo.Object).Delete(1);repo.Verify(r=>r.Remove(It.IsAny<Course>()),Times.Once);}
 [Fact] public async Task Null()=>await Assert.ThrowsAsync<ArgumentException>(()=>new CourseService(repo.Object).Create(null,1));
 [Fact] public async Task InvalidCredits()=>await Assert.ThrowsAsync<ArgumentException>(()=>new CourseService(repo.Object).Create(Valid() with {Credits=11},1));
 [Fact] public async Task Missing(){repo.Setup(r=>r.Find(99)).ReturnsAsync((Course?)null);await Assert.ThrowsAsync<KeyNotFoundException>(()=>new CourseService(repo.Object).Find(99));}
 [Fact] public async Task RepositoryFailure(){repo.Setup(r=>r.All()).ThrowsAsync(new InvalidOperationException());await Assert.ThrowsAsync<InvalidOperationException>(()=>new CourseService(repo.Object).All());}
}
