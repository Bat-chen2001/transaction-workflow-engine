namespace TransactionWorkflowEngine.Domain.DTOs;

public class TransitionTransactionDto
{
    public int ToStatusId { get; set; }
    public string? Reason { get; set; }
}
