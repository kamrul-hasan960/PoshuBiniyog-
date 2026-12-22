using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoshuBiniyog.API.Data;
using PoshuBiniyog.Model.Models;

namespace PoshuBiniyog.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class InvestmentsController(ApplicationDbContext db)
    : ControllerBase
{
    public record InvestmentRequest(
        int AnimalId,
        bool TermsAccepted
    );

    private const string TermsText =
        "1. Investor must pay the full purchase price of the animal.\n" +
        "2. Investor must pay 100% of actual monthly care expenses.\n" +
        "3. Farm Owner must submit itemised monthly expenses.\n" +
        "4. Monthly health checks must be recorded.\n" +
        "5. Minimum investment period is six months.\n" +
        "6. Early withdrawal is not allowed before six months.\n" +
        "7. No profit is payable on early withdrawal.\n" +
        "8. Investor receives 60% of net profit.\n" +
        "9. Farm Owner receives 40% of net profit.\n" +
        "10. Investor bears ordinary sale losses.\n" +
        "11. Investor bears natural death losses despite proper care.\n" +
        "12. Farm Owner reimburses verified losses caused by negligence.";

    [HttpGet]
    public async Task<IActionResult> GetInvestments()
    {
        var investments = await db.Investments
            .AsNoTracking()
            .Include(x => x.Animal)
            .OrderByDescending(x => x.Id)
            .ToListAsync();

        return Ok(investments);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetInvestment(int id)
    {
        var investment = await db.Investments
            .AsNoTracking()
            .Include(x => x.Animal)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (investment == null)
            return NotFound("Investment not found.");

        return Ok(investment);
    }

    [HttpGet("investor/{investorId:int}")]
    public async Task<IActionResult> GetInvestorInvestments(
        int investorId)
    {
        if (investorId <= 0)
            return BadRequest("Invalid investor ID.");

        if (User.IsInRole("Investor") &&
            investorId != db.ViewerId)
        {
            return Forbid();
        }

        var investments = await db.Investments
            .AsNoTracking()
            .Include(x => x.Animal)
            .Where(x => x.InvestorId == investorId)
            .OrderByDescending(x => x.Id)
            .ToListAsync();

        return Ok(investments);
    }

    [Authorize(Roles = "Investor")]
    [HttpPost]
    public async Task<IActionResult> AddInvestment(
        InvestmentRequest input)
    {
        if (input.AnimalId <= 0)
            return BadRequest("Select a valid animal.");

        if (!input.TermsAccepted)
        {
            return BadRequest(
                "You must accept the investment terms."
            );
        }

        int investorId = db.ViewerId;

        if (investorId <= 0)
            return Unauthorized();

        var investorExists = await db.Users
            .AnyAsync(x =>
                x.Id == investorId &&
                x.Role == "Investor" &&
                x.IsActive);

        if (!investorExists)
            return BadRequest("Invalid investor account.");

        var animal = await db.Animals
            .FirstOrDefaultAsync(x =>
                x.Id == input.AnimalId);

        if (animal == null)
            return NotFound("Animal not found.");

        if (animal.Status != "Available")
        {
            return Conflict(
                "Animal is no longer available."
            );
        }

        if (animal.PurchasePrice <= 0)
        {
            return BadRequest(
                "Invalid animal purchase price."
            );
        }

        var activeInvestmentExists =
            await db.Investments
                .IgnoreQueryFilters()
                .AnyAsync(x =>
                    x.AnimalId == animal.Id &&
                    x.Status == "Active");

        if (activeInvestmentExists)
        {
            return Conflict(
                "This animal already has an active investor."
            );
        }

        // Find the previous Rearing Cycle.
        var previousCycle =
            await db.Investments
                .IgnoreQueryFilters()
                .Where(x => x.AnimalId == animal.Id)
                .MaxAsync(x => (int?)x.RearingCycleNumber)
                ?? 0;

        int nextCycle = previousCycle + 1;

        var now = DateTime.Now;

        var investment = new Investment
        {
            AnimalId = animal.Id,
            InvestorId = investorId,

            RearingCycleNumber = nextCycle,

            PurchasePrice = animal.PurchasePrice,

            InvestmentDate = now,

            TermsAccepted = true,
            TermsAcceptedAt = now,

            InvestorProfitShare = 60,
            FarmerProfitShare = 40,

            Status = "Active"
        };

        var acceptedTerms = new InvestmentTerm
        {
            Investment = investment,

            Version = 1,

            TermsAndConditions = TermsText,

            InvestorProfitShare = 60,
            FarmerProfitShare = 40,

            MinimumInvestmentMonths = 6,

            EarlyWithdrawalAllowed = false,

            IsAccepted = true,

            AcceptedAt = now,

            CreatedAt = now
        };

        animal.Status = "Invested";

        db.Investments.Add(investment);

        db.InvestmentTerms.Add(acceptedTerms);

        await db.SaveChangesAsync();

        return Ok(new
        {
            Message = "Investment created successfully.",
            Investment = investment,
            AcceptedTerms = acceptedTerms
        });
    }

    [Authorize(Roles = "Administrator")]
    [HttpPut("{id:int}/complete")]
    public async Task<IActionResult> CompleteInvestment(int id)
    {
        var investment = await db.Investments
            .FirstOrDefaultAsync(x => x.Id == id);

        if (investment == null)
            return NotFound("Investment not found.");

        if (investment.Status != "Active")
        {
            return BadRequest(
                "Investment is not active."
            );
        }

        investment.Status = "Completed";

        // A manually completed rearing cycle makes a living, unsold
        // animal available for a future cycle. Sale and death workflows
        // set the animal to Sold/Deceased before this endpoint is used.
        var animal = await db.Animals
            .FirstOrDefaultAsync(x => x.Id == investment.AnimalId);

        if (animal != null && animal.Status == "Invested")
            animal.Status = "Available";

        await db.SaveChangesAsync();

        return Ok(new
        {
            Message = "Investment completed successfully."
        });
    }
}