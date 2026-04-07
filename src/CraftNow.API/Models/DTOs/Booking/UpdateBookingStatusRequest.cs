using System.ComponentModel.DataAnnotations;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Models.DTOs.Booking;

public class UpdateBookingStatusRequest
{
    [Required]
    public BookingStatus Status { get; set; }
}
