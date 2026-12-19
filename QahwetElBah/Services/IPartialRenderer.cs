using Microsoft.AspNetCore.Mvc;

namespace QahwetElBah.Services;

public interface IPartialRenderer
{
    Task<string> RenderAsync(ControllerContext context, string viewPath, object model);
}
