using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoshuBiniyog.API.Data;
using PoshuBiniyog.Model.Models;

namespace PoshuBiniyog.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class AnimalDeathReportsController(
    ApplicationDbContext db) : ControllerBase
{
    public record DeathReportRequest(
        int AnimalId,
        int InvestmentId,
        DateTime DeathDate,
        string Circumstances,
        string? EvidenceImagePath
    );

    public record ReviewRequest(
        string DeterminedCause,
        string ResponsibleParty,
        string DecisionReason,
        decimal VerifiedLossAmount
    );

    public record ReimbursementRequest(decimal Amount);

    [HttpGet]
    public async Task<IActionResult> GetReports()
    {
        var reports = await db.AnimalDeathReports
            .AsNoTracking()
            .Include(x => x.Animal)
            .OrderByDescending(x => x.Id)
            .ToListAsync();

        return Ok(reports);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetReport(int id)
    {
        var report = await db.AnimalDeathReports
            .AsNoTracking()
            .Include(x => x.Animal)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (report == null)
            return NotFound("Death report not found.");

        return Ok(report);
    }

    [Authorize(Roles = "FarmOwner")]
    [HttpPost]
    public async Task<IActionResult> AddReport(
        DeathReportRequest input)
    {
        if (input.AnimalId <= 0 ||
            input.InvestmentId <= 0)
            return BadRequest("Invalid animal or investment.");

        if (string.IsNullOrWhiteSpace(input.Circumstances))
            return BadRequest("Death circumstances are required.");

        if (input.Circumstances.Length > 2000)
            return BadRequest("Circumstances are too long.");

        if (input.EvidenceImagePath?.Length > 500)
            return BadRequest("Evidence path is too long.");

        if (input.DeathDate.Date > DateTime.Today)
            return BadRequest("Death date cannot be in the future.");

        var investment = await db.Investments
            .FirstOrDefaultAsync(x =>
                x.Id == input.InvestmentId &&
                x.AnimalId == input.AnimalId &&
                x.Status == "Active" &&
                x.Animal.FarmOwnerId == db.ViewerId);

        if (investment == null)
            return NotFound("Active investment not found for this farm.");

        if (input.DeathDate.Date < investment.InvestmentDate.Date)
            return BadRequest("Invalid death date.");

        if (await db.AnimalDeathReports.AnyAsync(
            x => x.InvestmentId == investment.Id))
            return Conflict("Death report already exists.");

        if (await db.AnimalSales.AnyAsync(
            x => x.InvestmentId == investment.Id))
            return Conflict("A sale report already exists.");

        var report = new AnimalDeathReport
        {
            AnimalId = investment.AnimalId,
            InvestmentId = investment.Id,
            DeathDate = input.DeathDate.Date,
            Circumstances = input.Circumstances.Trim(),
            EvidenceImagePath = input.EvidenceImagePath?.Trim(),
            ReportedById = db.ViewerId,
            ReviewStatus = "Pending",
            VerifiedLossAmount = 0,
            AmountRepaid = 0,
            OutstandingAmount = 0
        };

        db.AnimalDeathReports.Add(report);

        await db.SaveChangesAsync();

        return Ok(new
        {
            Message = "Death report submitted successfully.",
            Report = report
        });
    }

    [Authorize(Roles = "Administrator")]
    [HttpPut("{id:int}/review")]
    public async Task<IActionResult> ReviewReport(
        int id,
        ReviewRequest input)
    {
        var report = await db.AnimalDeathReports
            .Include(x => x.Investment)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (report == null)
            return NotFound("Death report not found.");

        if (report.ReviewStatus != "Pending")
            return BadRequest("Report has already been reviewed.");

        if (input.DeterminedCause is not ("Natural" or "Negligence"))
            return BadRequest("Cause must be Natural or Negligence.");

        string expectedParty =
            input.DeterminedCause == "Natural"
                ? "Investor"
                : "FarmOwner";

        if (input.ResponsibleParty != expectedParty)
            return BadRequest("Invalid responsible party.");

        if (string.IsNullOrWhiteSpace(input.DecisionReason))
            return BadRequest("Decision reason is required.");

        if (input.DecisionReason.Length > 2000)
            return BadRequest("Decision reason is too long.");

        var investment = report.Investment;

        if (investment.Status != "Active")
            return BadRequest("Investment is already closed.");

        if (await db.Settlements.AnyAsync(
            x => x.InvestmentId == investment.Id))
            return Conflict("Settlement already exists.");

        var careExpenses = await db.AnimalExpenses
            .Where(x =>
                x.InvestmentId == investment.Id &&
                x.Status == "Approved")
            .SumAsync(x => (decimal?)x.Amount) ?? 0m;

        decimal totalCost =
            investment.PurchasePrice + careExpenses;

        bool negligence =
            input.DeterminedCause == "Negligence";

        decimal reimbursement = 0m;

        if (negligence)
        {
            if (input.VerifiedLossAmount <= 0 ||
                input.VerifiedLossAmount > totalCost)
            {
                return BadRequest(
                    $"Verified reimbursement must be greater than zero and cannot exceed documented cost ৳{totalCost:N2}."
                );
            }

            reimbursement = input.VerifiedLossAmount;
        }

        // Natural death: investor bears the documented loss.
        // Negligence: farmer reimburses the verified amount.
        report.DeterminedCause = input.DeterminedCause;
        report.ResponsibleParty = expectedParty;
        report.DecisionReason = input.DecisionReason.Trim();

        report.VerifiedLossAmount =
            negligence ? reimbursement : totalCost;

        report.AmountRepaid = 0;
        report.OutstandingAmount = reimbursement;

        report.ReviewedById = db.ViewerId;
        report.ReviewedAt = DateTime.Now;
        report.ReviewStatus = "Reviewed";

        var settlement = new Settlement
        {
            InvestmentId = investment.Id,
            AnimalDeathReportId = report.Id,

            PurchaseCost = investment.PurchasePrice,
            TotalCareExpenses = careExpenses,

            SaleAmount = 0,
            NetProfit = -totalCost,

            InvestorCapitalReturn = 0,
            InvestorProfit = 0,
            FarmerProfit = 0,

            InvestorLoss = negligence ? 0 : totalCost,

            FarmerReimbursement = reimbursement,

            // No separately tracked unspent care-fund
            // balance is available in the current model.
            UnspentFundsReturn = 0,

            TotalInvestorReceivable = reimbursement,
            AmountPaid = 0,
            OutstandingAmount = reimbursement,

            SettlementType = "Death",

            Status = negligence ? "Approved" : "Completed",

            ApprovedById = db.ViewerId,
            ApprovedAt = DateTime.Now
        };

        investment.Status = "Completed";

        var animal = await db.Animals
            .FirstOrDefaultAsync(x => x.Id == report.AnimalId);

        if (animal != null)
            animal.Status = "Deceased";

        db.Settlements.Add(settlement);

        await db.SaveChangesAsync();

        return Ok(new
        {
            Message = negligence
                ? "Negligence confirmed. Reimbursement is due."
                : "Natural death confirmed. Investor bears the documented loss.",

            Report = report,
            Settlement = settlement
        });
    }

    [Authorize(Roles = "Administrator")]
    [HttpPut("{id:int}/reimbursement")]
    public async Task<IActionResult> RecordReimbursement(
        int id,
        ReimbursementRequest input)
    {
        if (input.Amount <= 0)
            return BadRequest("Invalid reimbursement amount.");

        var report = await db.AnimalDeathReports
            .FirstOrDefaultAsync(x => x.Id == id);

        if (report == null)
            return NotFound("Death report not found.");

        if (report.ReviewStatus != "Reviewed" ||
            report.ResponsibleParty != "FarmOwner")
            return BadRequest("No reimbursement is due.");

        if (input.Amount > report.OutstandingAmount)
            return BadRequest("Amount exceeds outstanding reimbursement.");

        var settlement = await db.Settlements
            .FirstOrDefaultAsync(x =>
                x.AnimalDeathReportId == report.Id);

        if (settlement == null ||
            settlement.Status != "Approved")
            return BadRequest("Approved settlement not found.");

        if (input.Amount > settlement.OutstandingAmount)
            return BadRequest("Amount exceeds settlement balance.");

        report.AmountRepaid += input.Amount;
        report.OutstandingAmount -= input.Amount;

        settlement.AmountPaid += input.Amount;
        settlement.OutstandingAmount -= input.Amount;

        if (settlement.OutstandingAmount == 0)
            settlement.Status = "Completed";

        await db.SaveChangesAsync();

        return Ok(new
        {
            Message = "Farmer reimbursement recorded successfully.",
            Report = report,
            Settlement = settlement
        });
    }
}