using System.Text.Json;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using QahwetElBah.ViewModels;

namespace QahwetElBah.Helpers;

public static class CheckoutFormState
{
    public static void Save(ITempDataDictionary tempData, CheckoutInput input, ModelStateDictionary modelState)
    {
        tempData["Checkout.Input"] = JsonSerializer.Serialize(input);
        tempData["Checkout.Errors"] = JsonSerializer.Serialize(modelState
            .Where(x => x.Value?.Errors.Count > 0)
            .ToDictionary(x => x.Key, x => x.Value!.Errors.Select(e =>
                string.IsNullOrEmpty(e.ErrorMessage) ? "القيمة دي مش مظبوطة، جرّب تاني." : e.ErrorMessage).ToArray()));
    }

    public static CheckoutInput Restore(ITempDataDictionary tempData, ModelStateDictionary modelState)
    {
        var input = tempData["Checkout.Input"] is string json
            ? JsonSerializer.Deserialize<CheckoutInput>(json) ?? new() : new CheckoutInput();
        if (tempData["Checkout.Errors"] is string errors)
        {
            foreach (var (key, messages) in JsonSerializer.Deserialize<Dictionary<string, string[]>>(errors) ?? [])
                foreach (var message in messages)
                    modelState.AddModelError(key, message);
        }
        return input;
    }
}
