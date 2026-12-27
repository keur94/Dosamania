using Microsoft.AspNetCore.Mvc;
using DosamaniaApi.DTOs;
using DosamaniaApi.Services.Interfaces;

namespace DosamaniaApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BillsController : ControllerBase
{
    private readonly IBillsService _billsService;

    public BillsController(IBillsService billsService)
    {
        _billsService = billsService;
    }

    [HttpGet]
    public async Task<ActionResult<List<BillDto>>> GetAll(
        [FromQuery] string? date,
        [FromQuery] string? startDate,
        [FromQuery] string? endDate,
        CancellationToken cancellationToken)
    {
        var bills = await _billsService.GetAllBillsAsync(date, startDate, endDate, cancellationToken);
        return Ok(bills);
    }

    [HttpPost("{orderId}")]
    public async Task<ActionResult<BillDto>> CreateBill(int orderId, CancellationToken cancellationToken)
    {
        var result = await _billsService.CreateBillAsync(orderId, cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound(result.ErrorMessage);
        }
        if (!result.IsSuccess)
        {
            return BadRequest(result.ErrorMessage);
        }

        return CreatedAtAction(nameof(GetAll), result.Data);
    }

    [HttpPut("{billId}/pay")]
    public async Task<ActionResult<BillDto>> PayBill(int billId, [FromBody] PayBillRequest request, CancellationToken cancellationToken)
    {
        var result = await _billsService.PayBillAsync(billId, request, cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound();
        }
        if (!result.IsSuccess)
        {
            return BadRequest(result.ErrorMessage);
        }

        return Ok(result.Data);
    }

    [HttpPut("{billId}/payment-method")]
    public async Task<ActionResult<BillDto>> UpdatePaymentMethod(int billId, [FromBody] UpdateBillPaymentMethodRequest request, CancellationToken cancellationToken)
    {
        var result = await _billsService.UpdateBillPaymentMethodAsync(billId, request, cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound(result.ErrorMessage);
        }
        if (!result.IsSuccess)
        {
            return BadRequest(result.ErrorMessage);
        }

        return Ok(result.Data);
    }

    [HttpPost("{billId}/send-to-captain")]
    public async Task<ActionResult<OrderDto>> SendToCaptain(int billId, CancellationToken cancellationToken)
    {
        var result = await _billsService.SendBillToCaptainAsync(billId, cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound(result.ErrorMessage);
        }
        if (!result.IsSuccess)
        {
            return BadRequest(result.ErrorMessage);
        }

        return Ok(result.Data);
    }

    [HttpPost("direct-takeaway")]
    public async Task<ActionResult<BillDto>> CreateDirectTakeawayBill([FromBody] DirectTakeawayBillRequest request, CancellationToken cancellationToken)
    {
        var result = await _billsService.CreateDirectTakeawayBillAsync(request, cancellationToken);
        if (!result.IsSuccess)
        {
            return BadRequest(result.ErrorMessage);
        }

        return CreatedAtAction(nameof(GetAll), result.Data);
    }

    [HttpPut("{billId}/takeaway-items")]
    public async Task<ActionResult<BillDto>> UpdateTakeawayBillItems(int billId, [FromBody] UpdateTakeawayBillItemsRequest request, CancellationToken cancellationToken)
    {
        var result = await _billsService.UpdateTakeawayBillItemsAsync(billId, request, cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound(result.ErrorMessage);
        }
        if (!result.IsSuccess)
        {
            return BadRequest(result.ErrorMessage);
        }

        return Ok(result.Data);
    }
}
