using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using QahwetElBah.Services;

namespace QahwetElBah.Tests.Helpers;

public static class MvcTestSetup
{
    public static T WithContext<T>(this T controller, HttpContext context) where T : Controller
    {
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = context,
            RouteData = new RouteData(),
            ActionDescriptor = new ControllerActionDescriptor()
        };
        controller.TempData = new TempDataDictionary(context, new MemoryTempDataProvider());
        controller.Url = new UrlHelper(controller.ControllerContext);
        return controller;
    }

    private sealed class MemoryTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
}

public sealed class FakePartialRenderer : IPartialRenderer
{
    public string? LastPath { get; private set; }
    public object? LastModel { get; private set; }

    public Task<string> RenderAsync(ControllerContext context, string viewPath, object model)
    {
        LastPath = viewPath;
        LastModel = model;
        return Task.FromResult("<div>Rendered partial</div>");
    }
}
