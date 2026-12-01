using System.IdentityModel.Tokens.Jwt;
using KodaStore.Application.Common;
using KodaStore.Application.DTOs;
using KodaStore.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace KodaStore.Api.Controllers;

[ApiController]
[Route("api/v1/orders")]
public sealed class OrderController : ControllerBase
{
  private readonly IOrderService _service;
  private readonly ILogger<OrderController> _logger;
  public OrderController(IOrderService service, ILogger<OrderController> logger)
  {
    _service = service;
    _logger = logger;
  }

  // GET
  [HttpGet]
  public async Task<ActionResult<IReadOnlyList<OrderSummaryResponse>>> GetPage(
      [FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
  {
    try
    {
      _logger.LogDebug("Test OrderController {Page} - {PageSize}", page, pageSize);

      return Ok(await _service.GetPageAsync(page, pageSize, ct));
    }
    catch (ArgumentException e)
    {
      return BadRequest(new
      ProblemDetails
      {
        Title = "Invalid Pagination",
        Detail = e.Message,
        Status = 400
      });
    }
  }

  [HttpGet("{id:long}")]
  public async Task<ActionResult<OrderDetailResponse>> GetById(
      [FromRoute] long id, CancellationToken ct
  )
  {
    var order = await _service.GetByIdAsync(id, ct);
    return order is null ? NotFound() : Ok(order);
  }

  [HttpPost]
  public async Task<ActionResult<OrderDetailResponse>> Create(
      [FromBody] CreateOrderRequest request, [FromHeader(Name = "Idempotency-Key")] string? rawKey, CancellationToken ct
  )
  {
    if (!Guid.TryParse(rawKey, out var idempotencyKey)
      || idempotencyKey == Guid.Empty)
    {
      return BadRequest(new ProblemDetails
      {
        Title = "Invalid Idempotency-Key",
        Detail = "Idempotency-Key wajib berupa GUID.",
        Status = StatusCodes.Status400BadRequest
      });
    }

    // Mengambil identitas user dari JWT.
    var subject = User
        .FindFirst(JwtRegisteredClaimNames.Sub)
        ?.Value;

    // Memastikan identitas user valid.
    if (!Guid.TryParse(subject, out var userId))
    {
      return Unauthorized();
    }

    try
    {
      var created = await _service.CreateAsync(request, ct);

      return CreatedAtAction(nameof(GetById), new { id = created.OrderId }, created);
    }
    catch (ArgumentException e)
    {
      return BadRequest(new
      ProblemDetails
      {
        Title = "Invalid Order",
        Detail = e.Message,
        Status = 400
      });
    }
  }

  [HttpPatch("{id:long}/confirm")]
  public async Task<ActionResult<OrderDetailResponse>> Confrim([FromRoute] long id, CancellationToken ct)
  {
    var result = await _service.ConfirmAsync(id, ct);
    return result switch
    {
      { IsSuccess: true } => Ok(result.Value),
      { Error.Type: ResultErrorType.NotFound } => NotFound(),
      { Error.Type: ResultErrorType.Conflict } => Conflict(new ProblemDetails
      {
        Title = "Invalid Order State",
        Detail = result.Error.Message,
        Status = StatusCodes.Status409Conflict
      }),
      _ => throw new InvalidOperationException("Jenis Result error belum terdaftar")
    };
  }
}