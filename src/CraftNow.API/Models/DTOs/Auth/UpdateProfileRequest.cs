using System.ComponentModel.DataAnnotations;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Models.DTOs.Auth;

public class UpdateProfileRequest
{
    [MaxLength(100)] public string? FirstName { get; set; }
    [MaxLength(100)] public string? LastName { get; set; }
    [MaxLength(1000)] public string? Bio { get; set; }
    [MaxLength(100)] public string? City { get; set; }
    [Phone] public string? PhoneNumber { get; set; }
    // Null = leave alone (most callers). A concrete value sets/changes the
    // user's email — used by the email-capture modal that gates legacy users
    // who registered before email became required.
    [EmailAddress, MaxLength(256)] public string? Email { get; set; }
    [MaxLength(500)] public string? ProfilePhotoUrl { get; set; }
    public List<TradeType>? Trades { get; set; }
    [MaxLength(500)] public string? AvailabilityNote { get; set; }
    public List<string>? PortfolioUrls { get; set; }
    [MaxLength(500)] public string? VerificationDocumentUrl { get; set; }
    [MaxLength(2000)] public string? AvailabilitySchedule { get; set; }

    /// <summary>
    /// Free-text location query used to set the craftsman's service coord. Empty
    /// string ("") explicitly clears the existing coord (used when a craftsman wants
    /// to opt out of distance sorting). Null leaves the current coord alone.
    /// Typical values: "Tbilisi", "Vake, Tbilisi", "Chavchavadze 40, Tbilisi".
    /// </summary>
    [MaxLength(300)] public string? ServiceLocationQuery { get; set; }

    /// <summary>
    /// Map visibility choice. Sent as one of "Off" | "Static" | "Live" to match
    /// the backend enum names. Null leaves the current mode alone.
    /// </summary>
    [MaxLength(10)] public string? MapPresenceMode { get; set; }
}
