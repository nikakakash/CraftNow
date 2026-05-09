using System.ComponentModel.DataAnnotations;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Models.DTOs.Credits;

public class PurchaseCreditsRequest
{
    [Required]
    public CreditPackType Pack { get; set; }
}
