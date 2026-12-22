using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoshuBiniyog.API.Data;
using PoshuBiniyog.Model.Models;

namespace PoshuBiniyog.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class RefundsController(ApplicationDbContext db)
    : ControllerBase
{
    public record RefundRequest(
        int InvestmentId,
        int SettlementId,
        decimal RefundAmount,
        string Reason,
        string PaymentMethod,
        string? TransactionReference
    );

    [HttpGet]
    public async Task<IActionResult> GetRefunds()
    {
        var refunds = await db.Refunds
            .AsNoTracking()
            .OrderByDescending(x => x.Id)
            .ToListAsync();

        return Ok(refunds);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetRefund(int id)
    {
        var refund = await db.Refunds
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (refund == null)
            return NotFound("Refund not found.");

        return Ok(refund);
    }

    public record InvestorRefundRequest(
        int InvestmentId,
        int SettlementId,
        decimal RefundAmount,
        string Reason,
        string PaymentMethod,
        string? TransactionReference
    );

    [Authorize(Roles = "Investor")]
    [HttpPost("request")]
    public async Task<IActionResult> RequestRefund(
        InvestorRefundRequest input)
    {
        if (input.InvestmentId <= 0 || input.SettlementId <= 0)
            return BadRequest("Invalid investment or settlement.");

        if (input.RefundAmount <= 0 ||
            decimal.Round(input.RefundAmount, 2) != input.RefundAmount)
            return BadRequest("Invalid refund amount.");

        if (string.IsNullOrWhiteSpace(input.Reason) || input.Reason.Length > 200)
            return BadRequest("A valid refund reason is required.");

        if (input.PaymentMethod is not ("Bank" or "MobileBanking" or "Cash"))
            return BadRequest("Invalid payment method.");

        if (input.TransactionReference?.Length > 100)
            return BadRequest("Transaction reference is too long.");

        var settlement = await db.Settlements.FirstOrDefaultAsync(x =>
            x.Id == input.SettlementId &&
            x.InvestmentId == input.InvestmentId &&
            x.Investment.InvestorId == db.ViewerId);

        if (settlement == null)
            return NotFound("Your settlement was not found.");

        if (settlement.Status != "Approved")
            return BadRequest("Only approved settlements can be refunded.");

        var pendingRefunds = await db.Refunds
            .Where(x => x.SettlementId == settlement.Id && x.Status == "Pending")
            .SumAsync(x => (decimal?)x.RefundAmount) ?? 0m;

        var available = settlement.OutstandingAmount - pendingRefunds;
        if (input.RefundAmount > available)
            return BadRequest($"Available refund balance is ৳{available:N2}.");

        var refund = new Refund
        {
            InvestmentId = settlement.InvestmentId,
            SettlementId = settlement.Id,
            RefundAmount = input.RefundAmount,
            Reason = input.Reason.Trim(),
            PaymentMethod = input.PaymentMethod,
            TransactionReference = input.TransactionReference?.Trim(),
            Status = "Pending",
            RefundDate = DateTime.Now
        };

        db.Refunds.Add(refund);
        await db.SaveChangesAsync();

        return Ok(new
        {
            Message = "Refund request submitted for administrator review.",
            Refund = refund
        });
    }

    [Authorize(Roles = "Administrator")]
    [HttpPost]
    public async Task<IActionResult> CreateRefund(
        RefundRequest input)
    {
        if (input.InvestmentId <= 0 ||
            input.SettlementId <= 0)
            return BadRequest("Invalid investment or settlement.");

        if (input.RefundAmount <= 0 ||
            decimal.Round(input.RefundAmount, 2) != input.RefundAmount)
            return BadRequest("Invalid refund amount.");

        if (string.IsNullOrWhiteSpace(input.Reason) ||
            input.Reason.Length > 200)
            return BadRequest("Valid refund reason is required.");

        if (string.IsNullOrWhiteSpace(input.PaymentMethod) ||
            input.PaymentMethod.Length > 50)
            return BadRequest("Valid payment method is required.");

        if (input.TransactionReference?.Length > 100)
            return BadRequest("Transaction reference is too long.");

        var settlement = await db.Settlements
            .FirstOrDefaultAsync(x =>
                x.Id == input.SettlementId &&
                x.InvestmentId == input.InvestmentId);

        if (settlement == null)
            return NotFound("Settlement not found.");

        if (settlement.Status != "Approved")
            return BadRequest("Settlement must be approved first.");

        var pendingRefunds = await db.Refunds
            .Where(x =>
                x.SettlementId == settlement.Id &&
                x.Status == "Pending")
            .SumAsync(x => (decimal?)x.RefundAmount) ?? 0m;

        var availableBalance =
            settlement.OutstandingAmount - pendingRefunds;

        if (input.RefundAmount > availableBalance)
        {
            return BadRequest(
                $"Available refund balance is ৳{availableBalance:N2}."
            );
        }

        var refund = new Refund
        {
            InvestmentId = settlement.InvestmentId,
            SettlementId = settlement.Id,
            RefundAmount = input.RefundAmount,
            Reason = input.Reason.Trim(),
            PaymentMethod = input.PaymentMethod.Trim(),
            TransactionReference =
                input.TransactionReference?.Trim(),
            Status = "Pending",
            RefundDate = DateTime.Now
        };

        db.Refunds.Add(refund);

        await db.SaveChangesAsync();

        return Ok(new
        {
            Message = "Refund request created successfully.",
            Refund = refund
        });
    }

    [Authorize(Roles = "Administrator")]
    [HttpPut("{id:int}/process")]
    public async Task<IActionResult> ProcessRefund(int id)
    {
        var refund = await db.Refunds
            .FirstOrDefaultAsync(x => x.Id == id);

        if (refund == null)
            return NotFound("Refund not found.");

        if (refund.Status != "Pending")
            return BadRequest("Refund is not pending.");

        if (!refund.SettlementId.HasValue)
            return BadRequest("Settlement reference is missing.");

        var settlement = await db.Settlements
            .FirstOrDefaultAsync(x =>
                x.Id == refund.SettlementId.Value &&
                x.InvestmentId == refund.InvestmentId);

        if (settlement == null ||
            settlement.Status != "Approved")
            return BadRequest("Approved settlement not found.");

        if (refund.RefundAmount <= 0 ||
            refund.RefundAmount > settlement.OutstandingAmount)
            return BadRequest("Invalid settlement refund balance.");

        refund.Status = "Processed";
        refund.ProcessedById = db.ViewerId;
        refund.ProcessedAt = DateTime.Now;

        settlement.AmountPaid += refund.RefundAmount;
        settlement.OutstandingAmount -= refund.RefundAmount;

        if (settlement.OutstandingAmount == 0)
            settlement.Status = "Completed";

        await db.SaveChangesAsync();

        return Ok(new
        {
            Message = "Refund processed successfully.",
            Refund = refund,
            Settlement = settlement
        });
    }

    [Authorize(Roles = "Administrator")]
    [HttpPut("{id:int}/reject")]
    public async Task<IActionResult> RejectRefund(int id)
    {
        var refund = await db.Refunds
            .FirstOrDefaultAsync(x => x.Id == id);

        if (refund == null)
            return NotFound("Refund not found.");

        if (refund.Status != "Pending")
            return BadRequest("Refund is not pending.");

        refund.Status = "Rejected";

        await db.SaveChangesAsync();

        return Ok(new
        {
            Message = "Refund rejected successfully."
        });
    }
}