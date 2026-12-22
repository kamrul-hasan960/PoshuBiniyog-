using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoshuBiniyog.API.Data;
using PoshuBiniyog.Model.Models;

namespace PoshuBiniyog.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class AnimalExpensesController(ApplicationDbContext db)
    : ControllerBase
{
    public record ExpenseRequest(
        int InvestmentId,
        string ExpenseCategory,
        string Description,
        decimal Amount,
        DateTime ExpenseDate,
        DateTime BillingMonth,
        string? ReceiptImagePath
    );

    [HttpGet]
    public async Task<IActionResult> GetExpenses()
    {
        var expenses = await db.AnimalExpenses
            .AsNoTracking()
            .OrderByDescending(x => x.ExpenseDate)
            .ThenByDescending(x => x.Id)
            .ToListAsync();

        return Ok(expenses);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetExpense(int id)
    {
        var expense = await db.AnimalExpenses
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (expense == null)
            return NotFound("Expense not found.");

        return Ok(expense);
    }

    [HttpGet("investment/{investmentId:int}")]
    public async Task<IActionResult> GetInvestmentExpenses(
        int investmentId)
    {
        var expenses = await db.AnimalExpenses
            .AsNoTracking()
            .Where(x => x.InvestmentId == investmentId)
            .OrderByDescending(x => x.ExpenseDate)
            .ToListAsync();

        return Ok(expenses);
    }

    [Authorize(Roles = "FarmOwner")]
    [HttpPost]
    public async Task<IActionResult> AddExpense(
        ExpenseRequest input)
    {
        if (input.InvestmentId <= 0)
            return BadRequest("Invalid investment.");

        if (input.Amount <= 0 ||
            decimal.Round(input.Amount, 2) != input.Amount)
        {
            return BadRequest("Enter a valid expense amount.");
        }

        if (string.IsNullOrWhiteSpace(input.ExpenseCategory))
            return BadRequest("Expense category is required.");

        if (string.IsNullOrWhiteSpace(input.Description))
            return BadRequest("Expense description is required.");

        if (input.ExpenseCategory.Length > 50 ||
            input.Description.Length > 250)
            return BadRequest("Expense information is too long.");

        var farmOwnerId = db.ViewerId;

        var investment = await db.Investments
            .FirstOrDefaultAsync(x =>
                x.Id == input.InvestmentId &&
                x.Status == "Active" &&
                x.Animal.FarmOwnerId == farmOwnerId);

        if (investment == null)
            return BadRequest("Active investment not found for this farm.");

        var expenseDate = input.ExpenseDate.Date;

        if (expenseDate < investment.InvestmentDate.Date ||
            expenseDate > DateTime.Today)
            return BadRequest("Invalid expense date.");

        var billingDate = input.BillingMonth.Date;

        var billingMonth = new DateTime(
            billingDate.Year,
            billingDate.Month,
            1);

        var firstMonth = new DateTime(
            investment.InvestmentDate.Year,
            investment.InvestmentDate.Month,
            1);

        var currentMonth = new DateTime(
            DateTime.Today.Year,
            DateTime.Today.Month,
            1);

        if (billingMonth < firstMonth ||
            billingMonth > currentMonth)
            return BadRequest("Invalid billing month.");

        if (billingMonth.Year != expenseDate.Year ||
            billingMonth.Month != expenseDate.Month)
        {
            return BadRequest(
                "Billing month must match the expense date month.");
        }

        var expense = new AnimalExpense
        {
            InvestmentId = investment.Id,
            ExpenseCategory = input.ExpenseCategory.Trim(),
            Description = input.Description.Trim(),
            Amount = input.Amount,
            ExpenseDate = expenseDate,
            BillingMonth = billingMonth,
            ReceiptImagePath = input.ReceiptImagePath,
            SubmittedById = farmOwnerId,
            Status = "Pending",
            ApprovedAt = null
        };

        db.AnimalExpenses.Add(expense);

        await db.SaveChangesAsync();

        return Ok(new
        {
            Message = "Expense submitted successfully.",
            Expense = expense
        });
    }

    [Authorize(Roles = "Administrator")]
    [HttpPut("{id:int}/approve")]
    public async Task<IActionResult> ApproveExpense(int id)
    {
        return await ReviewExpense(id, true);
    }

    [Authorize(Roles = "Administrator")]
    [HttpPut("{id:int}/reject")]
    public async Task<IActionResult> RejectExpense(int id)
    {
        return await ReviewExpense(id, false);
    }

    private async Task<IActionResult> ReviewExpense(
        int id,
        bool approve)
    {
        var expense = await db.AnimalExpenses
            .FirstOrDefaultAsync(x => x.Id == id);

        if (expense == null)
            return NotFound("Expense not found.");

        if (expense.Status != "Pending")
            return BadRequest("Expense has already been reviewed.");

        if (approve)
        {
            var investment = await db.Investments
                .AnyAsync(x =>
                    x.Id == expense.InvestmentId &&
                    x.Status == "Active");

            if (!investment)
                return BadRequest("Investment is not active.");
        }

        expense.Status = approve ? "Approved" : "Rejected";
        expense.ApprovedAt = approve ? DateTime.Now : null;

        await db.SaveChangesAsync();

        return Ok(new
        {
            Message = approve
                ? "Expense approved successfully."
                : "Expense rejected successfully.",
            expense.Id,
            expense.Status
        });
    }
}