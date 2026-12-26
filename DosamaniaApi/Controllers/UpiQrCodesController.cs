using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DosamaniaApi.DTOs;
using DosamaniaApi.Services.Interfaces;

namespace DosamaniaApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UpiQrCodesController : ControllerBase
{
    private readonly IUpiQrCodesService _upiQrCodesService;

    public UpiQrCodesController(IUpiQrCodesService upiQrCodesService)
    {
        _upiQrCodesService = upiQrCodesService;
    }

    [HttpGet]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<ActionResult<List<UpiQrCodeDto>>> GetAll(CancellationToken cancellationToken)
    {
        var items = await _upiQrCodesService.GetAllAsync(cancellationToken);
        return Ok(items);
    }

    [HttpGet("selected")]
    [Authorize]
    public async Task<ActionResult<UpiQrCodeDto?>> GetSelected(CancellationToken cancellationToken)
    {
        var selected = await _upiQrCodesService.GetSelectedAsync(cancellationToken);
        return Ok(selected);
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<ActionResult<UpiQrCodeDto>> Create([FromBody] CreateUpiQrCodeRequest request, CancellationToken cancellationToken)
    {
        var result = await _upiQrCodesService.CreateAsync(request, cancellationToken);
        if (!result.IsSuccess)
        {
            return BadRequest(new { message = result.ErrorMessage });
        }

        return CreatedAtAction(nameof(GetAll), new { id = result.Data!.Id }, result.Data);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<ActionResult<UpiQrCodeDto>> Update(int id, [FromBody] UpdateUpiQrCodeRequest request, CancellationToken cancellationToken)
    {
        var result = await _upiQrCodesService.UpdateAsync(id, request, cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound(new { message = result.ErrorMessage });
        }
        if (!result.IsSuccess)
        {
            return BadRequest(new { message = result.ErrorMessage });
        }

        return Ok(result.Data);
    }

    [HttpPut("{id}/active")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<ActionResult<UpiQrCodeDto>> SetActive(int id, [FromBody] SetUpiQrActiveRequest request, CancellationToken cancellationToken)
    {
        var result = await _upiQrCodesService.SetActiveAsync(id, request.IsActive, cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound(new { message = result.ErrorMessage });
        }
        if (!result.IsSuccess)
        {
            return BadRequest(new { message = result.ErrorMessage });
        }

        return Ok(result.Data);
    }

    [HttpPut("{id}/select")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<ActionResult<UpiQrCodeDto>> Select(int id, CancellationToken cancellationToken)
    {
        var result = await _upiQrCodesService.SelectAsync(id, cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound(new { message = result.ErrorMessage });
        }
        if (!result.IsSuccess)
        {
            return BadRequest(new { message = result.ErrorMessage });
        }

        return Ok(result.Data);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await _upiQrCodesService.DeleteAsync(id, cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound(new { message = result.ErrorMessage });
        }

        return NoContent();
    }
}
