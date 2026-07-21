using System.Text.Json;

namespace CraftNow.API.Models.DTOs.Notification;

public class NotificationDto
{
    public Guid Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? Body { get; set; }
    public string? Link { get; set; }

    /// <summary>
    /// Feature-specific payload (e.g. <c>{ credits, balance }</c>), parsed from
    /// the stored <c>MetadataJson</c>. The client uses <c>Type</c> + this to
    /// render localized copy in the viewer's current language.
    /// </summary>
    public JsonElement? Metadata { get; set; }

    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>Parse a stored MetadataJson string into a <see cref="JsonElement"/> (null-safe).</summary>
    public static JsonElement? ParseMetadata(string? metadataJson) =>
        string.IsNullOrEmpty(metadataJson) ? null : JsonSerializer.Deserialize<JsonElement>(metadataJson);
}

public class UnreadCountDto
{
    public int Count { get; set; }
}
