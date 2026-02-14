using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using TransactionWorkflowEngine.Domain.DTOs;
using TransactionWorkflowEngine.Domain.Entities;
using TransactionWorkflowEngine.Domain.Services;
using TransactionWorkflowEngine.Infrastructure.Data;

namespace TransactionWorkflowEngine.Infrastructure.Services;

public class WorkflowService : IWorkflowService
{
    private readonly ApplicationDbContext _context;
    private readonly IMemoryCache _cache;
    private const string CacheKeyPrefix = "workflow_transitions_";
    private static readonly TimeSpan CacheExpiration = TimeSpan.FromMinutes(30);

    public WorkflowService(ApplicationDbContext context, IMemoryCache cache)
    {
        _context = context;
        _cache = cache;
    }

    public async Task<bool> IsTransitionAllowedAsync(int fromStatusId, int toStatusId)
    {
        var cacheKey = $"{CacheKeyPrefix}{fromStatusId}";
        
        if (!_cache.TryGetValue(cacheKey, out HashSet<int>? allowedStatusIds))
        {
            var statusIds = await _context.TransactionStatusTransitions
                .Where(t => t.FromStatusId == fromStatusId)
                .Select(t => t.ToStatusId)
                .ToListAsync();

            allowedStatusIds = statusIds.ToHashSet();
            _cache.Set(cacheKey, allowedStatusIds, CacheExpiration);
        }

        return allowedStatusIds!.Contains(toStatusId);
    }

    public async Task<IEnumerable<AvailableTransitionDto>> GetAvailableTransitionsAsync(int transactionId)
    {
        var transaction = await _context.Transactions
            .Include(t => t.Status)
            .FirstOrDefaultAsync(t => t.Id == transactionId);

        if (transaction == null)
        {
            return Enumerable.Empty<AvailableTransitionDto>();
        }

        var cacheKey = $"{CacheKeyPrefix}{transaction.StatusId}";
        
        if (!_cache.TryGetValue(cacheKey, out HashSet<int>? allowedStatusIds))
        {
            var statusIds = await _context.TransactionStatusTransitions
                .Where(t => t.FromStatusId == transaction.StatusId)
                .Select(t => t.ToStatusId)
                .ToListAsync();

            allowedStatusIds = statusIds.ToHashSet();
            _cache.Set(cacheKey, allowedStatusIds, CacheExpiration);
        }

        var statuses = await _context.TransactionStatuses
            .Where(s => allowedStatusIds!.Contains(s.Id))
            .Select(s => new AvailableTransitionDto
            {
                ToStatusId = s.Id,
                ToStatusName = s.Name
            })
            .ToListAsync();

        return statuses;
    }

    public async Task RecordHistoryAsync(Transaction transaction, int fromStatusId, int toStatusId, string? reason)
    {
        var history = new TransactionHistory
        {
            TransactionId = transaction.Id,
            FromStatusId = fromStatusId,
            ToStatusId = toStatusId,
            Timestamp = DateTime.UtcNow,
            Reason = reason
        };

        _context.TransactionHistories.Add(history);
        await _context.SaveChangesAsync();
    }

    public void InvalidateCache(int statusId)
    {
        var cacheKey = $"{CacheKeyPrefix}{statusId}";
        _cache.Remove(cacheKey);
    }
}
