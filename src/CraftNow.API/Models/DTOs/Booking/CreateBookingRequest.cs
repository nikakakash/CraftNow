using System.ComponentModel.DataAnnotations;
using CraftNow.API.Infrastructure.Validation;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Models.DTOs.Booking;

public class CreateBookingRequest
{
    [Required]
    public Guid CraftsmanId { get; set; }

    [Required]
    public TradeType TradeType { get; set; }

    [Required, MaxLength(2000), NoControlCharacters]
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// M13 — client must send an ISO-8601 timestamp WITH offset
    /// (e.g. <c>2026-05-10T14:00:00+04:00</c> or <c>...Z</c>). Using
    /// <see cref="DateTimeOffset"/> rather than <see cref="DateTime"/>
    /// makes the deserializer reject naive local strings, so a customer
    /// in Tbilisi typing "2pm" can't be silently reinterpreted as UTC 2pm
    /// (a 4-hour drift) when the craftsman reads the booking. The service
    /// layer converts to UTC DateTime via <c>.UtcDateTime</c>.
    /// </summary>
    [Required]
    public DateTimeOffset PreferredDate { get; set; }

    [MaxLength(500), NoControlCharacters]
    public string? Address { get; set; }

    // [Phone] accepted "+7591000000" and "+995ABCDEFGHI" alike — too permissive
    // for a single-country marketplace. See GeorgianPhoneAttribute.
    [MaxLength(20), GeorgianPhone]
    public string? ContactPhone { get; set; }

    // M1: same cap + URL scheme validation as CreateJobRequestDto.
    [MaxCount(10), SafeUrl]
    public List<string>? ImageUrls { get; set; }
}
