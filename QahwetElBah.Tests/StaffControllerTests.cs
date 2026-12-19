using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using QahwetElBah.Controllers;
using QahwetElBah.Filters;
using QahwetElBah.Tests.Helpers;
using QahwetElBah.ViewModels;

namespace QahwetElBah.Tests;

public sealed class StaffControllerTests : IDisposable
{
    private readonly TestEnvironment _env = new();

    [Theory]
    [InlineData(nameof(StaffController.Orders))]
    [InlineData(nameof(StaffController.Bill))]
    [InlineData(nameof(StaffController.Today))]
    [InlineData(nameof(StaffController.Advance))]
    [InlineData(nameof(StaffController.CloseBill))]
    [InlineData(nameof(StaffController.Logout))]
    public void StaffPages_UnauthenticatedSession_RedirectsToPinPage(string actionName)
    {
        // Arrange: MVC runs this controller-wide filter before invoking the action.
        var filterAttribute = typeof(StaffController).GetCustomAttributes(typeof(ServiceFilterAttribute), true)
            .Cast<ServiceFilterAttribute>().Single();
        var context = CreateFilterContext(actionName);

        // Act
        new StaffPinFilter().OnAuthorization(context);

        // Assert
        filterAttribute.ServiceType.Should().Be(typeof(StaffPinFilter));
        var redirect = context.Result.Should().BeOfType<RedirectToActionResult>().Subject;
        redirect.ControllerName.Should().Be("Staff");
        redirect.ActionName.Should().Be("Login");
    }

    [Fact]
    public void Login_CorrectPin_GrantsSessionAccess()
    {
        // Arrange
        var controller = CreateController();

        // Act
        var result = controller.Login(new StaffLoginInput { Pin = "1234" });
        var protectedContext = CreateFilterContext(nameof(StaffController.Orders));
        new StaffPinFilter().OnAuthorization(protectedContext);

        // Assert
        _env.Session.GetString(StaffPinFilter.SessionKey).Should().Be("true");
        result.Should().BeOfType<RedirectToActionResult>().Which.ActionName.Should().Be("Orders");
        protectedContext.Result.Should().BeNull();
    }

    [Fact]
    public void Login_WrongPin_RejectsAccess()
    {
        // Arrange
        var controller = CreateController();

        // Act
        var result = controller.Login(new StaffLoginInput { Pin = "9999" });

        // Assert
        _env.Session.GetString(StaffPinFilter.SessionKey).Should().BeNull();
        controller.ModelState.IsValid.Should().BeFalse();
        result.Should().BeOfType<RedirectToActionResult>().Which.ActionName.Should().Be("Login");
        controller.Login().Should().BeOfType<ViewResult>();
        controller.ModelState.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Login_AnonymousEndpoint_AllowsOpeningPinPage()
    {
        // Arrange
        var context = CreateFilterContext(nameof(StaffController.Login));

        // Act
        new StaffPinFilter().OnAuthorization(context);

        // Assert
        context.Result.Should().BeNull();
    }

    [Fact]
    public void Logout_AuthenticatedSession_RemovesStaffAccess()
    {
        // Arrange
        _env.Session.SetString(StaffPinFilter.SessionKey, "true");
        var controller = CreateController();

        // Act
        controller.Logout();

        // Assert
        _env.Session.GetString(StaffPinFilter.SessionKey).Should().BeNull();
    }

    private StaffController CreateController()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["StaffPin"] = "1234" }).Build();
        return new StaffController(_env.Orders, _env.Reports, configuration, new FakePartialRenderer())
            .WithContext(_env.HttpContext);
    }

    private AuthorizationFilterContext CreateFilterContext(string actionName)
    {
        var method = typeof(StaffController).GetMethods().First(x => x.Name == actionName);
        var descriptor = new ControllerActionDescriptor
        {
            ActionName = actionName,
            ControllerName = "Staff",
            MethodInfo = method,
            EndpointMetadata = method.GetCustomAttributes(typeof(AllowAnonymousAttribute), true).ToList()
        };
        var actionContext = new ActionContext(_env.HttpContext, new RouteData(), descriptor);
        return new AuthorizationFilterContext(actionContext, new List<IFilterMetadata>());
    }

    public void Dispose() => _env.Dispose();
}
