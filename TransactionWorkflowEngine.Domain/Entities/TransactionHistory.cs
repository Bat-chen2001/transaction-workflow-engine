namespace TransactionWorkflowEngine.Domain.Entities;

public class TransactionHistory
{
    public int Id { get; set; }
    public int TransactionId { get; set; }
    public int FromStatusId { get; set; }
    public int ToStatusId { get; set; }
    public DateTime Timestamp { get; set; }
    public string? Reason { get; set; }
    public Transaction Transaction { get; set; } = null!;
    public TransactionStatus FromStatus { get; set; } = null!;
    public TransactionStatus ToStatus { get; set; } = null!;
}
