namespace TransactionWorkflowEngine.Domain.Entities;

public class TransactionStatusTransition
{
    public int Id { get; set; }
    public int FromStatusId { get; set; }
    public int ToStatusId { get; set; }
    public DateTime CreatedAt { get; set; }
    public TransactionStatus FromStatus { get; set; } = null!;
    public TransactionStatus ToStatus { get; set; } = null!;
}
