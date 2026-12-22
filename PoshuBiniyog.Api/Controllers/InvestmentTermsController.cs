using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoshuBiniyog.API.Data;

namespace PoshuBiniyog.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class InvestmentTermsController(
    ApplicationDbContext db) : ControllerBase
{
    [HttpGet("current")]
    public IActionResult GetCurrentTerms()
    {
        return Ok(new
        {
            Version = 1,

            InvestorProfitShare = 60,

            FarmerProfitShare = 40,

            MinimumInvestmentMonths = 6,

            EarlyWithdrawalAllowed = false,

            TermsAndConditions =
                "1. Investor must pay the full animal purchase price.\n" +
                "2. Investor must pay 100% of actual monthly care expenses.\n" +
                "3. Minimum investment period is six months.\n" +
                "4. Early withdrawal is not allowed before six months.\n" +
                "5. No profit is payable on early withdrawal.\n" +
                "6. Investor receives 60% of net profit.\n" +
                "7. Farmer receives 40% of net profit.\n" +
                "8. Investor bears ordinary sale losses.\n" +
                "9. Investor bears natural death losses despite proper care.\n" +
                "10. Farmer reimburses verified losses caused by negligence."
        });
    }

    [HttpGet("investment/{investmentId:int}")]
    public async Task<IActionResult> GetInvestmentTerms(
        int investmentId)
    {
        var terms = await db.InvestmentTerms
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.InvestmentId == investmentId);

        if (terms == null)
            return NotFound("Investment terms not found.");

        return Ok(terms);
    }
}