using OpenQA.Selenium;
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.Support.UI;
public class BrowserTests:IDisposable {
 readonly IWebDriver d; readonly WebDriverWait wait; readonly string url=Environment.GetEnvironmentVariable("EDUSPHERE_URL")??"https://localhost:44381/"; const string password="LocalTest!123";
 public BrowserTests(){var o=new EdgeOptions();d=new EdgeDriver(o);wait=new WebDriverWait(d,TimeSpan.FromSeconds(15));d.Navigate().GoToUrl(url);}
 IWebElement Find(By b)=>wait.Until(x=>{var el=x.FindElements(b).FirstOrDefault();return el is {Displayed:true,Enabled:true}?el:null;})!;
 void Click(string text)=>Find(By.XPath("//button[normalize-space(.)='"+text+"']")).Click();
 void Fill(string name,string value){var el=Find(By.Name(name));el.Clear();el.SendKeys(value);}
 string Register(string role){var email=Guid.NewGuid().ToString("N")+"@example.test";Click("Create account");Fill("name","Test "+role);var date=Find(By.Name("dateOfBirth"));((IJavaScriptExecutor)d).ExecuteScript("arguments[0].value='2000-01-01';",date);new SelectElement(Find(By.Name("designation"))).SelectByText(role);Fill("email",email);Fill("password",password);Click("Register");Find(By.XPath("//*[contains(text(),'Registration successful')]"));return email;}
 void Login(string email){Fill("email",email);Fill("password",password);Click("Login");Find(By.XPath("//h1[normalize-space(.)='Course catalog']"));}
 [Fact] public void RegistrationAndLogin(){Login(Register("Teacher"));Assert.NotNull(Find(By.XPath("//button[.='Add course']")));d.Navigate().Refresh();Find(By.XPath("//h1[.='Course catalog']"));Assert.True((bool)((IJavaScriptExecutor)d).ExecuteScript("return !!sessionStorage.getItem('token')"));}
 [Fact] public void TeacherCrud(){Login(Register("Teacher"));var code="T"+Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();Click("Add course");Fill("code",code);Fill("title","Browser course");Click("Save course");var card=By.CssSelector("[data-testid='course-"+code+"']");Find(card).FindElement(By.XPath(".//button[.='Edit']")).Click();Fill("title","Updated browser course");Click("Save course");Find(By.XPath("//h2[.='Updated browser course']"));Find(card).FindElement(By.XPath(".//button[.='Delete']")).Click();Click("Confirm delete");wait.Until(x=>x.FindElements(card).Count==0);}
 [Fact] public void StudentReadOnly(){Login(Register("Student"));Assert.Empty(d.FindElements(By.XPath("//button[.='Add course' or .='Edit' or .='Delete']")));var status=((IJavaScriptExecutor)d).ExecuteAsyncScript("const done=arguments[arguments.length-1];fetch('/api/courses',{method:'POST',headers:{Authorization:'Bearer '+sessionStorage.getItem('token'),'Content-Type':'application/json'},body:JSON.stringify({code:'DENIED',title:'Denied',credits:3})}).then(r=>done(r.status)).catch(()=>done(0));");Assert.Equal(403,Convert.ToInt32(status));}
 [Fact] public void Logout(){Login(Register("Student"));Click("Logout");Find(By.XPath("//button[.='Login']"));Assert.False((bool)((IJavaScriptExecutor)d).ExecuteScript("return !!sessionStorage.getItem('token')"));}
 public void Dispose(){d.Quit();d.Dispose();}
}
