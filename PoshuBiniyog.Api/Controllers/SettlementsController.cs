using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoshuBiniyog.API.Data;
using PoshuBiniyog.Model.Models;

namespace PoshuBiniyog.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class SettlementsController(ApplicationDbContext db)
    : ControllerBase
{
    public record SettlementPaymentRequest(decimal Amount);

    [HttpGet]
    public async Task<IActionResult> GetSettlements()
    {
        var settlements = await db.Settlements
            .AsNoTracking()
            .Include(x => x.Investment)
            .ThenInclude(x => x.Animal)
            .OrderByDescending(x => x.Id)
            .ToListAsync();

        return Ok(settlements);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetSettlement(int id)
    {
        var settlement = await db.Settlements
            .AsNoTracking()
            .Include(x => x.Investment)
            .ThenInclude(x => x.Animal)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (settlement == null)
            return NotFound("Settlement not found.");

        return Ok(settlement);
    }

    [HttpGet("investment/{investmentId:int}")]
    public async Task<IActionResult> GetByInvestment(
        int investmentId)
    {
        var settlement = await db.Settlements
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.InvestmentId == investmentId);

        if (settlement == null)
            return NotFound("Settlement not found.");

        return Ok(settlement);
    }

    [Authorize(Roles = "Administrator")]
    [HttpPut("{id:int}/approve")]
    public async Task<IActionResult> ApproveSettlement(int id)
    {
        var settlement = await db.Settlements
            .FirstOrDefaultAsync(x => x.Id == id);

        if (settlement == null)
            return NotFound("Settlement not found.");

        if (settlement.Status != "Pending")
            return BadRequest("Settlement is not pending.");

        if (settlement.OutstandingAmount < 0 ||
            settlement.AmountPaid < 0)
            return BadRequest("Invalid settlement balance.");

        settlement.Status = "Approved";
        settlement.ApprovedById = db.ViewerId;
        settlement.ApprovedAt = DateTime.Now;

        await db.SaveChangesAsync();

        return Ok(new
        {
            Message = "Settlement approved successfully.",
            Settlement = settlement
        });
    }

    [Authorize(Roles = "Administrator")]
    [HttpPut("{id:int}/payment")]
    public async Task<IActionResult> RecordSettlementPayment(
        int id,
        SettlementPaymentRequest input)
    {
        if (input.Amount <= 0 ||
            decimal.Round(input.Amount, 2) != input.Amount)
            return BadRequest("Invalid payment amount.");

        var settlement = await db.Settlements
            .FirstOrDefaultAsync(x => x.Id == id);

        if (settlement == null)
            return NotFound("Settlement not found.");

        if (settlement.Status != "Approved")
            return BadRequest("Settlement must be approved first.");

        if (input.Amount > settlement.OutstandingAmount)
            return BadRequest("Payment exceeds outstanding balance.");

        // Reserve money for refund requests already submitted.
        var pendingRefunds = await db.Refunds
            .Where(x =>
                x.SettlementId == settlement.Id &&
                x.Status == "Pending")
            .SumAsync(x => (decimal?)x.RefundAmount) ?? 0m;

        var availableBalance =
            settlement.OutstandingAmount - pendingRefunds;

        if (input.Amount > availableBalance)
        {
            return BadRequest(
                $"Available payment balance is ৳{availableBalance:N2}."
            );
        }

        settlement.AmountPaid += input.Amount;
        settlement.OutstandingAmount -= input.Amount;

        if (settlement.OutstandingAmount == 0)
            settlement.Status = "Completed";

        await db.SaveChangesAsync();

        return Ok(new
        {
            Message = "Settlement payment recorded successfully.",
            Settlement = settlement
        });
    }
}