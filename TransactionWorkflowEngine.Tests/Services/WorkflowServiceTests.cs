using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using TransactionWorkflowEngine.Domain.Entities;
using TransactionWorkflowEngine.Domain.Services;
using TransactionWorkflowEngine.Infrastructure.Data;
using TransactionWorkflowEngine.Infrastructure.Services;

namespace TransactionWorkflowEngine.Tests.Services;

public class WorkflowServiceTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly IMemoryCache _cache;
    private readonly IWorkflowService _workflowService;

    public WorkflowServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _cache = new MemoryCache(new MemoryCacheOptions());
        _workflowService = new WorkflowService(_context, _cache);

        SeedTestData();
    }

    private void SeedTestData()
    {
        var status1 = new TransactionStatus { Name = "STATUS1", CreatedAt = DateTime.UtcNow };
        var status2 = new TransactionStatus { Name = "STATUS2", CreatedAt = DateTime.UtcNow };
        var status3 = new TransactionStatus { Name = "STATUS3", CreatedAt = DateTime.UtcNow };

        _context.TransactionStatuses.AddRange(status1, status2, status3);
        _context.SaveChanges();

        var transition1 = new TransactionStatusTransition
        {
            FromStatusId = status1.Id,
            ToStatusId = status2.Id,
            CreatedAt = DateTime.UtcNow
        };

        _context.TransactionStatusTransitions.Add(transition1);
        _context.SaveChanges();
    }

    [Fact]
    public async Task IsTransitionAllowedAsync_ValidTransition_ReturnsTrue()
    {
        var status1 = await _context.TransactionStatuses.FirstAsync(s => s.Name == "STATUS1");
        var status2 = await _context.TransactionStatuses.FirstAsync(s => s.Name == "STATUS2");

        var result = await _workflowService.IsTransitionAllowedAsync(status1.Id, status2.Id);

        Assert.True(result);
    }

    [Fact]
    public async Task IsTransitionAllowedAsync_InvalidTransition_ReturnsFalse()
    {
        var status1 = await _context.TransactionStatuses.FirstAsync(s => s.Name == "STATUS1");
        var status3 = await _context.TransactionStatuses.FirstAsync(s => s.Name == "STATUS3");
        var result = await _workflowService.IsTransitionAllowedAsync(status1.Id, status3.Id);

        Assert.False(result);
    }

    [Fact]
    public async Task IsTransitionAllowedAsync_UsesCache_OnSecondCall()
    {
        var status1 = await _context.TransactionStatuses.FirstAsync(s => s.Name == "STATUS1");
        var status2 = await _context.TransactionStatuses.FirstAsync(s => s.Name == "STATUS2");
        var result1 = await _workflowService.IsTransitionAllowedAsync(status1.Id, status2.Id);
        Assert.True(result1);

        var transition = await _context.TransactionStatusTransitions
            .FirstAsync(t => t.FromStatusId == status1.Id && t.ToStatusId == status2.Id);
        _context.TransactionStatusTransitions.Remove(transition);
        await _context.SaveChangesAsync();

        var result2 = await _workflowService.IsTransitionAllowedAsync(status1.Id, status2.Id);
        Assert.True(result2); 
    }

    public void Dispose()
    {
        _context.Dispose();
        _cache.Dispose();
    }
}
