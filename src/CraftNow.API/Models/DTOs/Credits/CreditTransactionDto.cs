using CraftNow.API.Models.Enums;

namespace CraftNow.API.Models.DTOs.Credits;

public class CreditTransactionDto
{
    public Guid Id { get; set; }
    public int Amount { get; set; }
    public int BalanceAfter { get; set; }
    public CreditTransactionType Type { get; set; }
    public string TypeText { get; set; } = string.Empty;
    public string? ReferenceId { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
}
