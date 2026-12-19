using System.Text.Json;

namespace Designs.Web.Services;

/// <summary>Pages edit a copy, so nothing changes in the store until Save.</summary>
public static class Copy
{
    public static T Deep<T>(T value) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value))!;
}
