using TransactionWorkflowEngine.Domain.DTOs;
using TransactionWorkflowEngine.Domain.Entities;

namespace TransactionWorkflowEngine.Domain.Services;

public interface IWorkflowService
{
    Task<bool> IsTransitionAllowedAsync(int fromStatusId, int toStatusId);
    Task<IEnumerable<AvailableTransitionDto>> GetAvailableTransitionsAsync(int transactionId);
    Task RecordHistoryAsync(Transaction transaction, int fromStatusId, int toStatusId, string? reason);
}
