namespace TransactionWorkflowEngine.Domain.DTOs;

public class TransactionHistoryDto
{
    public int Id { get; set; }
    public int TransactionId { get; set; }
    public int FromStatusId { get; set; }
    public string FromStatusName { get; set; } = string.Empty;
    public int ToStatusId { get; set; }
    public string ToStatusName { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string? Reason { get; set; }
}
