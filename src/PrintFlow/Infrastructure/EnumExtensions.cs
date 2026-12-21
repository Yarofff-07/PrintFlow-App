using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace PrintFlow.Infrastructure;

public static class EnumExtensions
{
    /// <summary>Returns the name from the [Display] attribute, or the member name if there is none.</summary>
    public static string GetDisplayName(this Enum value) =>
        value.GetType().GetField(value.ToString())?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? value.ToString();
}
