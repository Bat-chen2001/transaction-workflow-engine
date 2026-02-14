namespace TransactionWorkflowEngine.Domain.Entities;

public class TransactionStatus
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    public ICollection<TransactionStatusTransition> FromTransitions { get; set; } = new List<TransactionStatusTransition>();
    public ICollection<TransactionStatusTransition> ToTransitions { get; set; } = new List<TransactionStatusTransition>();
}
