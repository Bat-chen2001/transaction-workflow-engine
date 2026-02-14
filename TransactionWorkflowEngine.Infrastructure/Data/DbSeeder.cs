using Microsoft.EntityFrameworkCore;
using TransactionWorkflowEngine.Domain.Entities;
using TransactionWorkflowEngine.Infrastructure.Data;

namespace TransactionWorkflowEngine.Infrastructure.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context)
    {
        await context.Database.EnsureCreatedAsync();

        if (await context.TransactionStatuses.AnyAsync())
        {
            return;
        }

        var created = new TransactionStatus { Name = "CREATED", Description = "Transaction has been created", CreatedAt = DateTime.UtcNow };
        var validated = new TransactionStatus { Name = "VALIDATED", Description = "Transaction has been validated", CreatedAt = DateTime.UtcNow };
        var processing = new TransactionStatus { Name = "PROCESSING", Description = "Transaction is being processed", CreatedAt = DateTime.UtcNow };
        var completed = new TransactionStatus { Name = "COMPLETED", Description = "Transaction has been completed", CreatedAt = DateTime.UtcNow };
        var failed = new TransactionStatus { Name = "FAILED", Description = "Transaction has failed", CreatedAt = DateTime.UtcNow };

        context.TransactionStatuses.AddRange(created, validated, processing, completed, failed);
        await context.SaveChangesAsync();

        context.TransactionStatusTransitions.Add(new TransactionStatusTransition
        {
            FromStatusId = created.Id,
            ToStatusId = validated.Id,
            CreatedAt = DateTime.UtcNow
        });

        context.TransactionStatusTransitions.Add(new TransactionStatusTransition
        {
            FromStatusId = validated.Id,
            ToStatusId = processing.Id,
            CreatedAt = DateTime.UtcNow
        });

        context.TransactionStatusTransitions.Add(new TransactionStatusTransition
        {
            FromStatusId = processing.Id,
            ToStatusId = completed.Id,
            CreatedAt = DateTime.UtcNow
        });

        context.TransactionStatusTransitions.Add(new TransactionStatusTransition
        {
            FromStatusId = processing.Id,
            ToStatusId = failed.Id,
            CreatedAt = DateTime.UtcNow
        });

        context.TransactionStatusTransitions.Add(new TransactionStatusTransition
        {
            FromStatusId = failed.Id,
            ToStatusId = validated.Id,
            CreatedAt = DateTime.UtcNow
        });

        await context.SaveChangesAsync();
    }
}
