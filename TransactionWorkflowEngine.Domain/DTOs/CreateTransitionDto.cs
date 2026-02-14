namespace TransactionWorkflowEngine.Domain.DTOs;

public class CreateTransitionDto
{
    public int FromStatusId { get; set; }
    public int ToStatusId { get; set; }
}
