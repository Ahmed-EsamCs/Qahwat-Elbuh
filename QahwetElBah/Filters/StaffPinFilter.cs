using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace QahwetElBah.Filters;

public class StaffPinFilter : IAuthorizationFilter
{
    public const string SessionKey = "QahwetElBah.StaffAuthenticated";

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        if (context.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any())
            return;

        if (context.HttpContext.Session.GetString(SessionKey) != "true")
            context.Result = new RedirectToActionResult("Login", "Staff", null);
    }
}
