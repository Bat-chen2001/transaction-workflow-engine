using Microsoft.EntityFrameworkCore;
using TransactionWorkflowEngine.Domain.Entities;

namespace TransactionWorkflowEngine.Infrastructure.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Transaction> Transactions { get; set; }
    public DbSet<TransactionStatus> TransactionStatuses { get; set; }
    public DbSet<TransactionStatusTransition> TransactionStatusTransitions { get; set; }
    public DbSet<TransactionHistory> TransactionHistories { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.Amount).HasPrecision(18, 2);
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.RowVersion).IsRowVersion();
            
            entity.HasOne(e => e.Status)
                .WithMany(s => s.Transactions)
                .HasForeignKey(e => e.StatusId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TransactionStatus>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).IsRequired();
            
            entity.HasIndex(e => e.Name).IsUnique();
        });

        modelBuilder.Entity<TransactionStatusTransition>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.CreatedAt).IsRequired();
            
            entity.HasOne(e => e.FromStatus)
                .WithMany(s => s.FromTransitions)
                .HasForeignKey(e => e.FromStatusId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(e => e.ToStatus)
                .WithMany(s => s.ToTransitions)
                .HasForeignKey(e => e.ToStatusId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasIndex(e => new { e.FromStatusId, e.ToStatusId }).IsUnique();
        });

        modelBuilder.Entity<TransactionHistory>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.Timestamp).IsRequired();
            entity.Property(e => e.Reason).HasMaxLength(1000);
            
            entity.HasOne(e => e.Transaction)
                .WithMany(t => t.History)
                .HasForeignKey(e => e.TransactionId)
                .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasOne(e => e.FromStatus)
                .WithMany()
                .HasForeignKey(e => e.FromStatusId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(e => e.ToStatus)
                .WithMany()
                .HasForeignKey(e => e.ToStatusId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
