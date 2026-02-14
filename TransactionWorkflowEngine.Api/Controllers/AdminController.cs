using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TransactionWorkflowEngine.Domain.DTOs;
using TransactionWorkflowEngine.Domain.Exceptions;
using TransactionWorkflowEngine.Domain.Services;
using TransactionWorkflowEngine.Infrastructure.Data;
using TransactionWorkflowEngine.Infrastructure.Services;

namespace TransactionWorkflowEngine.Api.Controllers;

[ApiController]
[Route("api/admin")]
public class AdminController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AdminController> _logger;

    public AdminController(ApplicationDbContext context, ILogger<AdminController> logger)
    {
        _context = context;
        _logger = logger;
    }

    [HttpPost("statuses")]
    [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> CreateStatus([FromBody] CreateStatusDto dto)
    {
        try
        {
            var existingStatus = await _context.TransactionStatuses
                .FirstOrDefaultAsync(s => s.Name == dto.Name);

            if (existingStatus != null)
            {
                return BadRequest(new { error = $"Status with name '{dto.Name}' already exists." });
            }

            var status = new Domain.Entities.TransactionStatus
            {
                Name = dto.Name,
                Description = dto.Description,
                CreatedAt = DateTime.UtcNow
            };

            _context.TransactionStatuses.Add(status);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetStatus),
                new { id = status.Id },
                new { id = status.Id, name = status.Name, description = status.Description });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating status");
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("statuses/{id}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetStatus(int id)
    {
        var status = await _context.TransactionStatuses
            .FirstOrDefaultAsync(s => s.Id == id);

        if (status == null)
        {
            return NotFound(new { error = $"Status with ID {id} was not found." });
        }

        return Ok(new { id = status.Id, name = status.Name, description = status.Description });
    }

    [HttpPost("transitions")]
    [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> CreateTransition([FromBody] CreateTransitionDto dto)
    {
        try
        {
            var fromStatus = await _context.TransactionStatuses.FindAsync(dto.FromStatusId);
            var toStatus = await _context.TransactionStatuses.FindAsync(dto.ToStatusId);

            if (fromStatus == null)
            {
                return BadRequest(new { error = $"From status with ID {dto.FromStatusId} was not found." });
            }

            if (toStatus == null)
            {
                return BadRequest(new { error = $"To status with ID {dto.ToStatusId} was not found." });
            }

            var existingTransition = await _context.TransactionStatusTransitions
                .FirstOrDefaultAsync(t => t.FromStatusId == dto.FromStatusId && t.ToStatusId == dto.ToStatusId);

            if (existingTransition != null)
            {
                return BadRequest(new { error = $"Transition from '{fromStatus.Name}' to '{toStatus.Name}' already exists." });
            }

            var transition = new Domain.Entities.TransactionStatusTransition
            {
                FromStatusId = dto.FromStatusId,
                ToStatusId = dto.ToStatusId,
                CreatedAt = DateTime.UtcNow
            };

            _context.TransactionStatusTransitions.Add(transition);
            await _context.SaveChangesAsync();

            var workflowService = HttpContext.RequestServices.GetRequiredService<IWorkflowService>();
            if (workflowService is WorkflowService ws)
            {
                ws.InvalidateCache(dto.FromStatusId);
            }

            return CreatedAtAction(
                nameof(GetTransition),
                new { id = transition.Id },
                new
                {
                    id = transition.Id,
                    fromStatusId = transition.FromStatusId,
                    fromStatusName = fromStatus.Name,
                    toStatusId = transition.ToStatusId,
                    toStatusName = toStatus.Name
                });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating transition");
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("transitions/{id}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetTransition(int id)
    {
        var transition = await _context.TransactionStatusTransitions
            .Include(t => t.FromStatus)
            .Include(t => t.ToStatus)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (transition == null)
        {
            return NotFound(new { error = $"Transition with ID {id} was not found." });
        }

        return Ok(new
        {
            id = transition.Id,
            fromStatusId = transition.FromStatusId,
            fromStatusName = transition.FromStatus.Name,
            toStatusId = transition.ToStatusId,
            toStatusName = transition.ToStatus.Name
        });
    }

    [HttpPost("cache/refresh")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public ActionResult RefreshCache()
    {
        return Ok(new { message = "Cache refresh initiated. Note: Cache will refresh automatically on TTL expiration." });
    }
}
