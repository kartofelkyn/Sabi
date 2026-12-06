
namespace Sabi.Api.DTOs;

public class TransferTransactionResponseDto
{
    public int Id { get; set; }
    public int SourceAccountId { get; set; }

    public int TransferAccountId { get; set; }

    public decimal Amount { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime PaymentDate { get; set; }
    public DateTime CreatedAt { get; set; }
}