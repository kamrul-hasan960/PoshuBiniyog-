using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoshuBiniyog.API.Data;
using PoshuBiniyog.Model.Models;

namespace PoshuBiniyog.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class AnimalSalesController(ApplicationDbContext db)
    : ControllerBase
{
    public record SaleRequest(
        int AnimalId,
        int InvestmentId,
        decimal SellingPrice,
        DateTime SaleDate,
        string BuyerName,
        string? Description
    );

    [HttpGet]
    public async Task<IActionResult> GetSales()
    {
        var sales = await db.AnimalSales
            .AsNoTracking()
            .Include(x => x.Animal)
            .OrderByDescending(x => x.Id)
            .ToListAsync();

        return Ok(sales);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetSale(int id)
    {
        var sale = await db.AnimalSales
            .AsNoTracking()
            .Include(x => x.Animal)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (sale == null)
            return NotFound("Sale report not found.");

        return Ok(sale);
    }

    [Authorize(Roles = "FarmOwner")]
    [HttpPost]
    public async Task<IActionResult> AddSale(SaleRequest input)
    {
        if (input.AnimalId <= 0 || input.InvestmentId <= 0)
            return BadRequest("Invalid animal or investment.");

        if (input.SellingPrice <= 0)
            return BadRequest("Selling price must be greater than zero.");

        if (string.IsNullOrWhiteSpace(input.BuyerName) ||
            input.BuyerName.Length > 150)
            return BadRequest("Valid buyer name is required.");

        if (input.Description?.Length > 500)
            return BadRequest("Description is too long.");

        if (input.SaleDate.Date > DateTime.Today)
            return BadRequest("Sale date cannot be in the future.");

        var investment = await db.Investments
            .FirstOrDefaultAsync(x =>
                x.Id == input.InvestmentId &&
                x.AnimalId == input.AnimalId &&
                x.Status == "Active" &&
                x.Animal.FarmOwnerId == db.ViewerId);

        if (investment == null)
            return NotFound("Active investment not found for this farm.");

        if (input.SaleDate.Date < investment.InvestmentDate.Date)
            return BadRequest("Sale date cannot be before investment date.");

        if (await db.AnimalSales.AnyAsync(
            x => x.InvestmentId == investment.Id))
            return Conflict("Sale report already exists.");

        if (await db.AnimalDeathReports.AnyAsync(
            x => x.InvestmentId == investment.Id))
            return Conflict("A death report already exists.");

        var sale = new AnimalSale
        {
            AnimalId = investment.AnimalId,
            InvestmentId = investment.Id,
            PurchasePrice = investment.PurchasePrice,
            TotalCareExpenses = 0,
            SellingPrice = input.SellingPrice,
            NetProfit = 0,
            SaleDate = input.SaleDate.Date,
            BuyerName = input.BuyerName.Trim(),
            Description = input.Description?.Trim(),
            ReportedById = db.ViewerId,
            Status = "Pending"
        };

        db.AnimalSales.Add(sale);

        await db.SaveChangesAsync();

        return Ok(new
        {
            Message = "Sale report submitted successfully.",
            Sale = sale
        });
    }

    [Authorize(Roles = "Administrator")]
    [HttpPut("{id:int}/approve")]
    public async Task<IActionResult> ApproveSale(int id)
    {
        var sale = await db.AnimalSales
            .FirstOrDefaultAsync(x => x.Id == id);

        if (sale == null)
            return NotFound("Sale report not found.");

        if (sale.Status != "Pending")
            return BadRequest("Sale report is not pending.");

        var investment = await db.Investments
            .FirstOrDefaultAsync(x =>
                x.Id == sale.InvestmentId &&
                x.Status == "Active");

        if (investment == null)
            return BadRequest("Active investment not found.");

        if (await db.Settlements.AnyAsync(
            x => x.InvestmentId == investment.Id))
            return Conflict("Settlement already exists.");

        if (await db.AnimalDeathReports.AnyAsync(
            x => x.InvestmentId == investment.Id))
            return Conflict("Death report already exists.");

        var expenses = await db.AnimalExpenses
            .Where(x =>
                x.InvestmentId == investment.Id &&
                x.Status == "Approved")
            .SumAsync(x => (decimal?)x.Amount) ?? 0m;

        decimal totalCost =
            investment.PurchasePrice + expenses;

        decimal netProfit =
            sale.SellingPrice - totalCost;

        decimal investorShare = investment.InvestorProfitShare;
        decimal farmerShare = investment.FarmerProfitShare;

        if (investorShare < 0 || farmerShare < 0 ||
            investorShare + farmerShare != 100)
        {
            return BadRequest("Invalid profit-sharing ratio.");
        }

        decimal capitalReturn =
            Math.Min(sale.SellingPrice, totalCost);

        decimal investorProfit = netProfit > 0
            ? Math.Round(netProfit * investorShare / 100m, 2)
            : 0m;

        decimal farmerProfit = netProfit > 0
            ? netProfit - investorProfit
            : 0m;

        decimal investorLoss = netProfit < 0
            ? Math.Abs(netProfit)
            : 0m;

        decimal receivable =
            capitalReturn + investorProfit;

        var settlement = new Settlement
        {
            InvestmentId = investment.Id,
            AnimalSaleId = sale.Id,

            PurchaseCost = investment.PurchasePrice,
            TotalCareExpenses = expenses,
            SaleAmount = sale.SellingPrice,
            NetProfit = netProfit,

            InvestorCapitalReturn = capitalReturn,
            InvestorProfit = investorProfit,
            FarmerProfit = farmerProfit,
            InvestorLoss = investorLoss,

            FarmerReimbursement = 0,
            UnspentFundsReturn = 0,

            TotalInvestorReceivable = receivable,
            AmountPaid = 0,
            OutstandingAmount = receivable,

            SettlementType = "Sale",
            Status = "Pending"
        };

        sale.PurchasePrice = investment.PurchasePrice;
        sale.TotalCareExpenses = expenses;
        sale.NetProfit = netProfit;
        sale.Status = "Approved";
        sale.ApprovedById = db.ViewerId;
        sale.ApprovedAt = DateTime.Now;

        investment.Status = "Completed";

        var animal = await db.Animals
            .FirstOrDefaultAsync(x => x.Id == sale.AnimalId);

        if (animal != null)
            animal.Status = "Sold";

        db.Settlements.Add(settlement);

        await db.SaveChangesAsync();

        return Ok(new
        {
            Message = "Sale approved and settlement created.",
            Sale = sale,
            Settlement = settlement
        });
    }

    [Authorize(Roles = "Administrator")]
    [HttpPut("{id:int}/reject")]
    public async Task<IActionResult> RejectSale(int id)
    {
        var sale = await db.AnimalSales
            .FirstOrDefaultAsync(x => x.Id == id);

        if (sale == null)
            return NotFound("Sale report not found.");

        if (sale.Status != "Pending")
            return BadRequest("Sale report is not pending.");

        sale.Status = "Rejected";

        await db.SaveChangesAsync();

        return Ok(new
        {
            Message = "Sale report rejected."
        });
    }
}