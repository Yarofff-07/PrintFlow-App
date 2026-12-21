using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace PrintFlow.Infrastructure;

/// <summary>
/// Reads decimals written with either a comma or a point. The default binder accepts only
/// the Ukrainian comma, while many people type a point.
/// </summary>
public class DecimalModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext context)
    {
        var result = context.ValueProvider.GetValue(context.ModelName);
        if (result == ValueProviderResult.None)
        {
            return Task.CompletedTask;
        }

        context.ModelState.SetModelValue(context.ModelName, result);

        var text = result.FirstValue ?? "";
        if (string.IsNullOrWhiteSpace(text) && context.ModelMetadata.IsReferenceOrNullableType)
        {
            context.Result = ModelBindingResult.Success(null);
        }
        else if (TryParse(text, out var value))
        {
            context.Result = ModelBindingResult.Success(value);
        }
        else
        {
            var messages = context.ModelMetadata.ModelBindingMessageProvider;
            context.ModelState.TryAddModelError(
                context.ModelName,
                messages.AttemptedValueIsInvalidAccessor(text, context.ModelMetadata.GetDisplayName()));
        }

        return Task.CompletedTask;
    }

    public static bool TryParse(string text, out decimal value)
    {
        // Spaces, including the non-breaking ones, separate thousands in Ukrainian.
        var normalized = string.Concat(text.Where(c => !char.IsWhiteSpace(c))).Replace(',', '.');
        return decimal.TryParse(
            normalized,
            NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out value);
    }
}

public class DecimalModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context) =>
        context.Metadata.UnderlyingOrModelType == typeof(decimal) ? new DecimalModelBinder() : null;
}
