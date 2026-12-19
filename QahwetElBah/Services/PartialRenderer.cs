using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace QahwetElBah.Services;

public class PartialRenderer(IRazorViewEngine engine, ITempDataProvider tempDataProvider,
    IModelMetadataProvider metadata) : IPartialRenderer
{
    public async Task<string> RenderAsync(ControllerContext context, string viewPath, object model)
    {
        var result = engine.GetView(null, viewPath, isMainPage: false);
        if (!result.Success)
            throw new InvalidOperationException($"Partial view not found: {viewPath}");

        using var writer = new StringWriter();
        var viewContext = new ViewContext(context, result.View,
            new ViewDataDictionary(metadata, new ModelStateDictionary()) { Model = model },
            new TempDataDictionary(context.HttpContext, tempDataProvider), writer, new HtmlHelperOptions());
        await result.View.RenderAsync(viewContext);
        return writer.ToString();
    }
}
