using TransactionWorkflowEngine.Domain.DTOs;
using TransactionWorkflowEngine.Domain.Entities;

namespace TransactionWorkflowEngine.Domain.Services;

public interface ITransactionService
{
    Task<TransactionDto> CreateTransactionAsync(CreateTransactionDto dto);
    Task<TransactionDto?> GetTransactionAsync(int id);
    Task<TransactionDto> TransitionTransactionAsync(int id, TransitionTransactionDto dto);
    Task<IEnumerable<AvailableTransitionDto>> GetAvailableTransitionsAsync(int id);
    Task<IEnumerable<TransactionHistoryDto>> GetTransactionHistoryAsync(int id);
}
