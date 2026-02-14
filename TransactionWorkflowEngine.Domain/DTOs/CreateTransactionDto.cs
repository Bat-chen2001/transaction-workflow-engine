namespace TransactionWorkflowEngine.Domain.DTOs;

public class CreateTransactionDto
{
    public string? Description { get; set; }
    public decimal Amount { get; set; }
}
