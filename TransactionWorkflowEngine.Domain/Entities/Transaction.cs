namespace TransactionWorkflowEngine.Domain.Entities;

public class Transaction
{
    public int Id { get; set; }
    public int StatusId { get; set; }
    public string? Description { get; set; }
    public decimal Amount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public TransactionStatus Status { get; set; } = null!;
    public ICollection<TransactionHistory> History { get; set; } = new List<TransactionHistory>();
}
