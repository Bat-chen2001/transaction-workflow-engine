using Microsoft.AspNetCore.Mvc;
using TransactionWorkflowEngine.Domain.DTOs;
using TransactionWorkflowEngine.Domain.Exceptions;
using TransactionWorkflowEngine.Domain.Services;

namespace TransactionWorkflowEngine.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TransactionsController : ControllerBase
{
    private readonly ITransactionService _transactionService;
    private readonly ILogger<TransactionsController> _logger;

    public TransactionsController(
        ITransactionService transactionService,
        ILogger<TransactionsController> logger)
    {
        _transactionService = transactionService;
        _logger = logger;
    }

    [HttpPost]
    [ProducesResponseType(typeof(TransactionDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TransactionDto>> CreateTransaction([FromBody] CreateTransactionDto dto)
    {
        try
        {
            var transaction = await _transactionService.CreateTransactionAsync(dto);
            return CreatedAtAction(
                nameof(GetTransaction),
                new { id = transaction.Id },
                transaction);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating transaction");
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(TransactionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TransactionDto>> GetTransaction(int id)
    {
        var transaction = await _transactionService.GetTransactionAsync(id);
        
        if (transaction == null)
        {
            return NotFound(new { error = $"Transaction with ID {id} was not found." });
        }

        return Ok(transaction);
    }

    [HttpPost("{id}/transition")]
    [ProducesResponseType(typeof(TransactionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TransactionDto>> TransitionTransaction(
        int id,
        [FromBody] TransitionTransactionDto dto)
    {
        try
        {
            var transaction = await _transactionService.TransitionTransactionAsync(id, dto);
            return Ok(transaction);
        }
        catch (TransactionNotFoundException ex)
        {
            _logger.LogWarning(ex, "Transaction not found: {TransactionId}", id);
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidTransitionException ex)
        {
            _logger.LogWarning(ex, "Invalid transition for transaction {TransactionId}", id);
            return BadRequest(new { error = ex.Message });
        }
        catch (ConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict for transaction {TransactionId}", id);
            return Conflict(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error transitioning transaction {TransactionId}", id);
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("{id}/available-transitions")]
    [ProducesResponseType(typeof(IEnumerable<AvailableTransitionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<AvailableTransitionDto>>> GetAvailableTransitions(int id)
    {
        var transaction = await _transactionService.GetTransactionAsync(id);
        
        if (transaction == null)
        {
            return NotFound(new { error = $"Transaction with ID {id} was not found." });
        }

        var transitions = await _transactionService.GetAvailableTransitionsAsync(id);
        return Ok(transitions);
    }

    [HttpGet("{id}/history")]
    [ProducesResponseType(typeof(IEnumerable<TransactionHistoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<TransactionHistoryDto>>> GetTransactionHistory(int id)
    {
        var transaction = await _transactionService.GetTransactionAsync(id);
        
        if (transaction == null)
        {
            return NotFound(new { error = $"Transaction with ID {id} was not found." });
        }

        var history = await _transactionService.GetTransactionHistoryAsync(id);
        return Ok(history);
    }
}
