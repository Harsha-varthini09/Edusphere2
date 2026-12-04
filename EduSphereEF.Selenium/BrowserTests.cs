using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using Xunit;
using System;
using System.Linq;

public class BrowserTests : IDisposable
{
    private readonly IWebDriver d;
    private readonly WebDriverWait wait;

    private readonly string url =
        Environment.GetEnvironmentVariable("EDUSPHERE_URL")
        ?? "https://localhost:44381/";

    private const string password = "LocalTest!123";

    // Initialize Chrome browser
    public BrowserTests()
    {
        var options = new ChromeOptions();

        options.AddArgument("--start-maximized");

        d = new ChromeDriver(options);

        wait = new WebDriverWait(
            d, TimeSpan.FromSeconds(20));

        d.Navigate().GoToUrl(url);
    }

    // Find visible and enabled element
    IWebElement Find(By locator)
    {
        wait.Message = "Unable to find: " + locator;

        return wait.Until(driver =>
        {
            try
            {
                return driver.FindElements(locator)
                    .FirstOrDefault(e =>
                        e.Displayed && e.Enabled);
            }
            catch (StaleElementReferenceException)
            {
                return null;
            }
        })!;
    }

    // Click button with retry
    void Click(string text)
    {
        Console.WriteLine("Clicking: " + text);

        var locator = By.XPath(
            "//button[normalize-space(.)='" + text + "']"
        );

        ClickElement(locator);
    }

    // Click using a specific locator
    void ClickElement(By locator)
    {
        wait.Message = "Unable to click: " + locator;

        wait.Until(driver =>
        {
            try
            {
                var button = driver.FindElements(locator)
                    .FirstOrDefault(e =>
                        e.Displayed && e.Enabled);

                if (button == null)
                    return false;

                ((IJavaScriptExecutor)d).ExecuteScript(
                    "arguments[0].scrollIntoView({block:'center'});",
                    button
                );

                button.Click();

                return true;
            }
            catch (ElementClickInterceptedException)
            {
                return false;
            }
            catch (StaleElementReferenceException)
            {
                return false;
            }
            catch (ElementNotInteractableException)
            {
                return false;
            }
        });
    }

    // Fill input field
    void Fill(string name, string value)
    {
        var element = Find(By.Name(name));

        element.Clear();
        element.SendKeys(value);
    }

    // Register a new test account
    string Register(string role)
    {
        var email = Guid.NewGuid()
            .ToString("N") + "@example.test";

        Click("Create account");

        Fill("name", "Test " + role);

        var date = Find(By.Name("dateOfBirth"));

        ((IJavaScriptExecutor)d).ExecuteScript(
            @"const input = arguments[0];
              const setter = Object.getOwnPropertyDescriptor(
                  HTMLInputElement.prototype, 'value').set;
              setter.call(input, '2000-01-01');
              input.dispatchEvent(
                  new Event('input', { bubbles: true }));
              input.dispatchEvent(
                  new Event('change', { bubbles: true }));",
            date
        );

        new SelectElement(
            Find(By.Name("designation"))
        ).SelectByText(role);

        Fill("email", email);
        Fill("password", password);

        Click("Register");

        Find(By.XPath(
            "//*[contains(text(),'Registration successful')]"
        ));

        return email;
    }

    // Login to application
    void Login(string email)
    {
        Fill("email", email);
        Fill("password", password);

        Click("Login");

        Find(By.XPath(
            "//h1[normalize-space(.)='Course catalog']"
        ));
    }

    // TEST 1: Registration and Login
    [Fact]
    public void RegistrationAndLogin()
    {
        Login(Register("Teacher"));

        Assert.NotNull(
            Find(By.XPath(
                "//button[normalize-space(.)='Add course']"
            ))
        );

        d.Navigate().Refresh();

        Find(By.XPath(
            "//h1[normalize-space(.)='Course catalog']"
        ));

        var tokenExists = (bool)
            ((IJavaScriptExecutor)d).ExecuteScript(
                "return !!sessionStorage.getItem('token');"
            );

        Assert.True(tokenExists);
    }

    // TEST 2: Teacher CRUD operations
    [Fact]
    public void TeacherCrud()
    {
        Login(Register("Teacher"));

        var code = "T" + Guid.NewGuid()
            .ToString("N")[..10].ToUpperInvariant();

        Console.WriteLine("STEP 1: Adding course");

        Click("Add course");

        Fill("code", code);
        Fill("title", "Browser course");

        // Fill credits if the field is available
        var credits = d.FindElements(By.Name("credits"))
            .FirstOrDefault(e => e.Displayed && e.Enabled);

        if (credits != null &&
            credits.TagName.Equals(
                "input", StringComparison.OrdinalIgnoreCase))
        {
            credits.Clear();
            credits.SendKeys("3");
        }

        Console.WriteLine("STEP 2: Saving course");

        Click("Save course");

        var card = By.CssSelector(
            "[data-testid='course-" + code + "']"
        );

        Console.WriteLine("STEP 3: Finding created course");

        Assert.NotNull(Find(card));

        Console.WriteLine("STEP 4: Editing course");

        var editButton = By.XPath(
            "//*[@data-testid='course-" + code + "']" +
            "//button[normalize-space(.)='Edit']"
        );

        ClickElement(editButton);

        Fill("title", "Updated browser course");

        Console.WriteLine("STEP 5: Saving updated course");

        Click("Save course");

        Assert.NotNull(
            Find(By.XPath(
                "//h2[normalize-space(.)='Updated browser course']"
            ))
        );

        Console.WriteLine("STEP 6: Deleting course");

        var deleteButton = By.XPath(
            "//*[@data-testid='course-" + code + "']" +
            "//button[normalize-space(.)='Delete']"
        );

        ClickElement(deleteButton);

        Console.WriteLine("STEP 7: Confirming deletion");

        Click("Confirm delete");

        wait.Message = "Deleted course is still present";

        wait.Until(driver =>
            driver.FindElements(card).Count == 0
        );

        Assert.Empty(d.FindElements(card));

        Console.WriteLine("Teacher CRUD test completed");
    }

    // TEST 3: Student authorization
    [Fact]
    public void StudentReadOnly()
    {
        Login(Register("Student"));

        Assert.Empty(
            d.FindElements(By.XPath(
                "//button[" +
                "normalize-space(.)='Add course' or " +
                "normalize-space(.)='Edit' or " +
                "normalize-space(.)='Delete']"
            ))
        );

        var status = ((IJavaScriptExecutor)d)
            .ExecuteAsyncScript(@"
                const done = arguments[arguments.length - 1];

                fetch('/api/courses', {
                    method: 'POST',
                    headers: {
                        Authorization:
                            'Bearer ' +
                            sessionStorage.getItem('token'),
                        'Content-Type': 'application/json'
                    },
                    body: JSON.stringify({
                        code: 'DENIED',
                        title: 'Denied',
                        credits: 3
                    })
                })
                .then(response => done(response.status))
                .catch(() => done(0));
            ");

        Assert.Equal(403, Convert.ToInt32(status));
    }

    // TEST 4: Logout
    [Fact]
    public void Logout()
    {
        Login(Register("Student"));

        Click("Logout");

        Find(By.XPath(
            "//button[normalize-space(.)='Login']"
        ));

        var tokenExists = (bool)
            ((IJavaScriptExecutor)d).ExecuteScript(
                "return !!sessionStorage.getItem('token');"
            );

        Assert.False(tokenExists);
    }

    // Close browser after each test
    public void Dispose()
    {
        try
        {
            d.Quit();
        }
        finally
        {
            d.Dispose();
        }
    }
}