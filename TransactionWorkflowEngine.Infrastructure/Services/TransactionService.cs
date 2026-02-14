using Microsoft.EntityFrameworkCore;
using TransactionWorkflowEngine.Domain.DTOs;
using TransactionWorkflowEngine.Domain.Entities;
using TransactionWorkflowEngine.Domain.Exceptions;
using TransactionWorkflowEngine.Domain.Services;
using TransactionWorkflowEngine.Infrastructure.Data;

namespace TransactionWorkflowEngine.Infrastructure.Services;

public class TransactionService : ITransactionService
{
    private readonly ApplicationDbContext _context;
    private readonly IWorkflowService _workflowService;

    public TransactionService(ApplicationDbContext context, IWorkflowService workflowService)
    {
        _context = context;
        _workflowService = workflowService;
    }

    public async Task<TransactionDto> CreateTransactionAsync(CreateTransactionDto dto)
    {
        var createdStatus = await _context.TransactionStatuses
            .FirstOrDefaultAsync(s => s.Name == "CREATED");

        if (createdStatus == null)
        {
            throw new InvalidOperationException("CREATED status not found. Please ensure seed data is loaded.");
        }

        var transaction = new Transaction
        {
            Description = dto.Description,
            Amount = dto.Amount,
            StatusId = createdStatus.Id,
            CreatedAt = DateTime.UtcNow
        };

        _context.Transactions.Add(transaction);
        await _context.SaveChangesAsync();

        await _workflowService.RecordHistoryAsync(transaction, createdStatus.Id, createdStatus.Id, "Transaction created");

        return await MapToDtoAsync(transaction.Id);
    }

    public async Task<TransactionDto?> GetTransactionAsync(int id)
    {
        var transaction = await _context.Transactions
            .Include(t => t.Status)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (transaction == null)
        {
            return null;
        }

        return await MapToDtoAsync(id);
    }

    public async Task<TransactionDto> TransitionTransactionAsync(int id, TransitionTransactionDto dto)
    {
        var transaction = await _context.Transactions
            .Include(t => t.Status)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (transaction == null)
        {
            throw new TransactionNotFoundException(id);
        }

        var fromStatusId = transaction.StatusId;
        var toStatusId = dto.ToStatusId;

        if (!await _workflowService.IsTransitionAllowedAsync(fromStatusId, toStatusId))
        {
            throw new InvalidTransitionException(
                $"Transition from status '{transaction.Status.Name}' (ID: {fromStatusId}) to status ID {toStatusId} is not allowed.");
        }

        var originalRowVersion = transaction.RowVersion;
        
        transaction.StatusId = toStatusId;
        transaction.UpdatedAt = DateTime.UtcNow;

        try
        {
            _context.Entry(transaction).Property(t => t.RowVersion).OriginalValue = originalRowVersion;
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyException(
                $"Transaction {id} was modified by another process. Please refresh and try again.");
        }

        await _workflowService.RecordHistoryAsync(transaction, fromStatusId, toStatusId, dto.Reason);

        return await MapToDtoAsync(id);
    }

    public async Task<IEnumerable<AvailableTransitionDto>> GetAvailableTransitionsAsync(int id)
    {
        return await _workflowService.GetAvailableTransitionsAsync(id);
    }

    public async Task<IEnumerable<TransactionHistoryDto>> GetTransactionHistoryAsync(int id)
    {
        return await _context.TransactionHistories
            .Include(h => h.FromStatus)
            .Include(h => h.ToStatus)
            .Where(h => h.TransactionId == id)
            .OrderByDescending(h => h.Timestamp)
            .Select(h => new TransactionHistoryDto
            {
                Id = h.Id,
                TransactionId = h.TransactionId,
                FromStatusId = h.FromStatusId,
                FromStatusName = h.FromStatus.Name,
                ToStatusId = h.ToStatusId,
                ToStatusName = h.ToStatus.Name,
                Timestamp = h.Timestamp,
                Reason = h.Reason
            })
            .ToListAsync();
    }

    private async Task<TransactionDto> MapToDtoAsync(int transactionId)
    {
        var transaction = await _context.Transactions
            .Include(t => t.Status)
            .FirstAsync(t => t.Id == transactionId);

        return new TransactionDto
        {
            Id = transaction.Id,
            StatusId = transaction.StatusId,
            StatusName = transaction.Status.Name,
            Description = transaction.Description,
            Amount = transaction.Amount,
            CreatedAt = transaction.CreatedAt,
            UpdatedAt = transaction.UpdatedAt
        };
    }
}
