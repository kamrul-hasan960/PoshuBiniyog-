using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoshuBiniyog.API.Data;
using PoshuBiniyog.Model.Models;

namespace PoshuBiniyog.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class PaymentsController(ApplicationDbContext db)
    : ControllerBase
{
    public record PaymentRequest(
        int InvestmentId,
        int? ExpenseId,
        string PaymentType,
        decimal Amount,
        string PaymentMethod,
        string? TransactionReference,
        DateTime PaymentDate
    );

    [HttpGet]
    public async Task<IActionResult> GetPayments()
    {
        var payments = await db.Payments
            .AsNoTracking()
            .OrderByDescending(x => x.PaymentDate)
            .ThenByDescending(x => x.Id)
            .ToListAsync();

        return Ok(payments);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetPayment(int id)
    {
        var payment = await db.Payments
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (payment == null)
            return NotFound("Payment not found.");

        return Ok(payment);
    }

    [HttpGet("investment/{investmentId:int}")]
    public async Task<IActionResult> GetPaymentsByInvestment(
        int investmentId)
    {
        var payments = await db.Payments
            .AsNoTracking()
            .Where(x => x.InvestmentId == investmentId)
            .OrderByDescending(x => x.PaymentDate)
            .ToListAsync();

        return Ok(payments);
    }

    [Authorize(Roles = "Investor")]
    [HttpPost]
    public async Task<IActionResult> AddPayment(
        PaymentRequest input)
    {
        if (input.InvestmentId <= 0)
            return BadRequest("Invalid investment.");

        if (input.Amount <= 0 ||
            decimal.Round(input.Amount, 2) != input.Amount)
            return BadRequest("Invalid payment amount.");

        if (string.IsNullOrWhiteSpace(input.PaymentMethod))
            return BadRequest("Payment method is required.");

        var allowedMethods = new[]
        {
            "Bank",
            "MobileBanking",
            "Cash"
        };

        if (!allowedMethods.Contains(input.PaymentMethod))
            return BadRequest("Invalid payment method.");

        if (input.PaymentDate.Date > DateTime.Today)
            return BadRequest("Payment date cannot be in the future.");

        var investment = await db.Investments
            .FirstOrDefaultAsync(x =>
                x.Id == input.InvestmentId &&
                x.InvestorId == db.ViewerId &&
                x.Status == "Active");

        if (investment == null)
            return NotFound("Your active investment was not found.");

        if (input.PaymentDate.Date <
            investment.InvestmentDate.Date)
            return BadRequest("Invalid payment date.");

        if (input.PaymentType == "Investment")
        {
            if (input.ExpenseId.HasValue)
                return BadRequest("Investment payment cannot have an expense ID.");

            var paidAmount = await db.Payments
                .Where(x =>
                    x.InvestmentId == investment.Id &&
                    x.PaymentType == "Investment" &&
                    (x.Status == "Pending" ||
                     x.Status == "Verified"))
                .SumAsync(x => (decimal?)x.Amount) ?? 0;

            var remaining =
                investment.PurchasePrice - paidAmount;

            if (input.Amount > remaining)
                return BadRequest(
                    $"Payment exceeds remaining investment balance. Remaining: {remaining:N2}"
                );
        }
        else if (input.PaymentType == "CareExpense")
        {
            if (!input.ExpenseId.HasValue)
                return BadRequest("Expense ID is required.");

            var expense = await db.AnimalExpenses
                .FirstOrDefaultAsync(x =>
                    x.Id == input.ExpenseId.Value &&
                    x.InvestmentId == investment.Id &&
                    x.Status == "Approved");

            if (expense == null)
                return BadRequest("Approved expense not found.");

            var paidAmount = await db.Payments
                .Where(x =>
                    x.ExpenseId == expense.Id &&
                    (x.Status == "Pending" ||
                     x.Status == "Verified"))
                .SumAsync(x => (decimal?)x.Amount) ?? 0;

            var remaining = expense.Amount - paidAmount;

            if (input.Amount > remaining)
                return BadRequest(
                    $"Payment exceeds remaining expense balance. Remaining: {remaining:N2}"
                );
        }
        else
        {
            return BadRequest("Invalid payment type.");
        }

        var payment = new Payment
        {
            InvestmentId = investment.Id,
            ExpenseId = input.ExpenseId,
            PaymentType = input.PaymentType,
            Amount = input.Amount,
            PaymentMethod = input.PaymentMethod,
            TransactionReference =
                input.TransactionReference?.Trim(),
            PaymentDate = input.PaymentDate.Date,
            Status = "Pending",
            VerifiedById = null,
            VerifiedAt = null
        };

        db.Payments.Add(payment);

        await db.SaveChangesAsync();

        return Ok(new
        {
            Message = "Payment submitted successfully.",
            Payment = payment
        });
    }

    [Authorize(Roles = "Administrator")]
    [HttpPut("{id:int}/verify")]
    public async Task<IActionResult> VerifyPayment(int id)
    {
        var payment = await db.Payments
            .FirstOrDefaultAsync(x => x.Id == id);

        if (payment == null)
            return NotFound("Payment not found.");

        if (payment.Status != "Pending")
            return BadRequest("Payment is not pending.");

        payment.Status = "Verified";
        payment.VerifiedById = db.ViewerId;
        payment.VerifiedAt = DateTime.Now;

        await db.SaveChangesAsync();

        return Ok(new
        {
            Message = "Payment verified successfully.",
            Payment = payment
        });
    }

    [Authorize(Roles = "Administrator")]
    [HttpPut("{id:int}/reject")]
    public async Task<IActionResult> RejectPayment(int id)
    {
        var payment = await db.Payments
            .FirstOrDefaultAsync(x => x.Id == id);

        if (payment == null)
            return NotFound("Payment not found.");

        if (payment.Status != "Pending")
            return BadRequest("Payment is not pending.");

        payment.Status = "Rejected";

        await db.SaveChangesAsync();

        return Ok(new
        {
            Message = "Payment rejected successfully."
        });
    }
}