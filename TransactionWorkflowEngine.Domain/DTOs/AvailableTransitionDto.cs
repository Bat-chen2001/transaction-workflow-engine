namespace TransactionWorkflowEngine.Domain.DTOs;

public class AvailableTransitionDto
{
    public int ToStatusId { get; set; }
    public string ToStatusName { get; set; } = string.Empty;
}
