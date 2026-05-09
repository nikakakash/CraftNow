using CraftNow.API.Models.Enums;

namespace CraftNow.API.Models.DTOs.Credits;

public class CreditPackInfoDto
{
    public CreditPackType Pack { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal PriceGel { get; set; }
    public int Credits { get; set; }
    public decimal PerCredit { get; set; }
}
