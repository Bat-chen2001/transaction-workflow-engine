using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TransactionWorkflowEngine.Domain.DTOs;
using TransactionWorkflowEngine.Infrastructure.Data;

namespace TransactionWorkflowEngine.Tests.Controllers;

public class TransactionsControllerTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private const string TestDatabaseName = "TransactionsTestDb";

    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private readonly IServiceScope _scope;
    private readonly ApplicationDbContext _context;

    public TransactionsControllerTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));
                if (descriptor != null)
                {
                    services.Remove(descriptor);
                }

                services.AddDbContext<ApplicationDbContext>(options =>
                {
                    options.UseInMemoryDatabase(TestDatabaseName);
                });
            });
        });

        _client = _factory.CreateClient();
        _scope = _factory.Services.CreateScope();
        _context = _scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        SeedTestData();
    }

    private void SeedTestData()
    {
        var created = new Domain.Entities.TransactionStatus 
        { 
            Name = "CREATED", 
            CreatedAt = DateTime.UtcNow 
        };
        var validated = new Domain.Entities.TransactionStatus 
        { 
            Name = "VALIDATED", 
            CreatedAt = DateTime.UtcNow 
        };
        var processing = new Domain.Entities.TransactionStatus 
        { 
            Name = "PROCESSING", 
            CreatedAt = DateTime.UtcNow 
        };

        _context.TransactionStatuses.AddRange(created, validated, processing);
        _context.SaveChanges();

        _context.TransactionStatusTransitions.Add(new Domain.Entities.TransactionStatusTransition
        {
            FromStatusId = created.Id,
            ToStatusId = validated.Id,
            CreatedAt = DateTime.UtcNow
        });

        _context.TransactionStatusTransitions.Add(new Domain.Entities.TransactionStatusTransition
        {
            FromStatusId = validated.Id,
            ToStatusId = processing.Id,
            CreatedAt = DateTime.UtcNow
        });

        _context.SaveChanges();
    }

    [Fact]
    public async Task CreateTransaction_ValidRequest_ReturnsCreated()
    {
        var dto = new CreateTransactionDto
        {
            Description = "Test Transaction",
            Amount = 100.50m
        };
        var response = await _client.PostAsJsonAsync("/api/transactions", dto);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var transaction = await response.Content.ReadFromJsonAsync<TransactionDto>();
        Assert.NotNull(transaction);
        Assert.Equal("CREATED", transaction.StatusName);
        Assert.Equal(100.50m, transaction.Amount);
    }

    [Fact]
    public async Task GetTransaction_ExistingId_ReturnsTransaction()
    {
        var createDto = new CreateTransactionDto { Amount = 50m };
        var createResponse = await _client.PostAsJsonAsync("/api/transactions", createDto);
        var createdTransaction = await createResponse.Content.ReadFromJsonAsync<TransactionDto>();
        var response = await _client.GetAsync($"/api/transactions/{createdTransaction!.Id}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var transaction = await response.Content.ReadFromJsonAsync<TransactionDto>();
        Assert.NotNull(transaction);
        Assert.Equal(createdTransaction.Id, transaction.Id);
    }

    [Fact]
    public async Task TransitionTransaction_ValidTransition_ReturnsOk()
    {
        var createDto = new CreateTransactionDto { Amount = 50m };
        var createResponse = await _client.PostAsJsonAsync("/api/transactions", createDto);
        var createdTransaction = await createResponse.Content.ReadFromJsonAsync<TransactionDto>();
        var createdStatus = await _context.TransactionStatuses.FirstAsync(s => s.Name == "CREATED");
        var validatedStatus = await _context.TransactionStatuses.FirstAsync(s => s.Name == "VALIDATED");
        var transitionDto = new TransitionTransactionDto
        {
            ToStatusId = validatedStatus.Id,
            Reason = "Validation passed"
        };

        var response = await _client.PostAsJsonAsync(
            $"/api/transactions/{createdTransaction!.Id}/transition", 
            transitionDto);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var transaction = await response.Content.ReadFromJsonAsync<TransactionDto>();
        Assert.NotNull(transaction);
        Assert.Equal("VALIDATED", transaction.StatusName);
    }

    [Fact]
    public async Task TransitionTransaction_InvalidTransition_ReturnsBadRequest()
    {
        var createDto = new CreateTransactionDto { Amount = 50m };
        var createResponse = await _client.PostAsJsonAsync("/api/transactions", createDto);
        var createdTransaction = await createResponse.Content.ReadFromJsonAsync<TransactionDto>();
        var processingStatus = await _context.TransactionStatuses.FirstAsync(s => s.Name == "PROCESSING");
        var transitionDto = new TransitionTransactionDto
        {
            ToStatusId = processingStatus.Id
        };
        var response = await _client.PostAsJsonAsync(
            $"/api/transactions/{createdTransaction!.Id}/transition", 
            transitionDto);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetAvailableTransitions_ReturnsAvailableTransitions()
    {
        var createDto = new CreateTransactionDto { Amount = 50m };
        var createResponse = await _client.PostAsJsonAsync("/api/transactions", createDto);
        var createdTransaction = await createResponse.Content.ReadFromJsonAsync<TransactionDto>();
        var response = await _client.GetAsync($"/api/transactions/{createdTransaction!.Id}/available-transitions");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var transitions = await response.Content.ReadFromJsonAsync<List<AvailableTransitionDto>>();
        Assert.NotNull(transitions);
        Assert.Single(transitions);
        Assert.Equal("VALIDATED", transitions[0].ToStatusName);
    }

    public void Dispose()
    {
        _context.Dispose();
        _scope.Dispose();
        _client.Dispose();
    }
}
