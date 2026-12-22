using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoshuBiniyog.API.Data;
using PoshuBiniyog.Model.Models;

namespace PoshuBiniyog.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class HealthChecksController(ApplicationDbContext db)
    : ControllerBase
{
    public record HealthCheckRequest(
        int AnimalId,
        int InvestmentId,
        DateTime CheckDate,
        string Findings,
        string? RecommendedFollowUp,
        string? VeterinarianName,
        string? ReportImagePath
    );

    [HttpGet]
    public async Task<IActionResult> GetHealthChecks()
    {
        var records = await db.HealthChecks
            .AsNoTracking()
            .OrderByDescending(x => x.CheckDate)
            .ThenByDescending(x => x.Id)
            .ToListAsync();

        return Ok(records);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetHealthCheck(int id)
    {
        var record = await db.HealthChecks
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (record == null)
            return NotFound("Health record not found.");

        return Ok(record);
    }

    [HttpGet("animal/{animalId:int}")]
    public async Task<IActionResult> GetByAnimal(int animalId)
    {
        var records = await db.HealthChecks
            .AsNoTracking()
            .Where(x => x.AnimalId == animalId)
            .OrderByDescending(x => x.CheckDate)
            .ToListAsync();

        return Ok(records);
    }

    [HttpGet("investment/{investmentId:int}")]
    public async Task<IActionResult> GetByInvestment(
        int investmentId)
    {
        var records = await db.HealthChecks
            .AsNoTracking()
            .Where(x => x.InvestmentId == investmentId)
            .OrderByDescending(x => x.CheckDate)
            .ToListAsync();

        return Ok(records);
    }

    [Authorize(Roles = "FarmOwner")]
    [HttpPost]
    public async Task<IActionResult> AddHealthCheck(
        HealthCheckRequest input)
    {
        if (input.AnimalId <= 0 ||
            input.InvestmentId <= 0)
            return BadRequest("Invalid animal or investment.");

        if (string.IsNullOrWhiteSpace(input.Findings))
            return BadRequest("Medical findings are required.");

        if (input.Findings.Length > 1000)
            return BadRequest("Medical findings are too long.");

        if (input.RecommendedFollowUp?.Length > 1000)
            return BadRequest("Follow-up information is too long.");

        if (input.VeterinarianName?.Length > 100)
            return BadRequest("Veterinarian name is too long.");

        if (input.ReportImagePath?.Length > 500)
            return BadRequest("Report path is too long.");

        var farmOwnerId = db.ViewerId;

        var investment = await db.Investments
            .FirstOrDefaultAsync(x =>
                x.Id == input.InvestmentId &&
                x.AnimalId == input.AnimalId &&
                x.Status == "Active" &&
                x.Animal.FarmOwnerId == farmOwnerId);

        if (investment == null)
            return BadRequest(
                "Active investment not found for this farm.");

        var checkDate = input.CheckDate.Date;

        if (checkDate > DateTime.Today)
            return BadRequest("Health check date cannot be in the future.");

        var firstAllowedDate =
            investment.InvestmentDate.Date.AddMonths(1);

        if (checkDate < firstAllowedDate)
        {
            return BadRequest(
                $"First health check is allowed from {firstAllowedDate:dd MMM yyyy}."
            );
        }

        var monthStart = new DateTime(
            checkDate.Year,
            checkDate.Month,
            1);

        var nextMonth = monthStart.AddMonths(1);

        var alreadyExists = await db.HealthChecks
            .AnyAsync(x =>
                x.InvestmentId == investment.Id &&
                x.CheckDate >= monthStart &&
                x.CheckDate < nextMonth);

        if (alreadyExists)
        {
            return Conflict(
                "A health check already exists for this month."
            );
        }

        var health = new HealthCheck
        {
            AnimalId = investment.AnimalId,
            InvestmentId = investment.Id,

            CheckDate = checkDate,

            Findings = input.Findings.Trim(),

            RecommendedFollowUp =
                input.RecommendedFollowUp?.Trim(),

            VeterinarianName =
                input.VeterinarianName?.Trim(),

            ReportImagePath =
                input.ReportImagePath?.Trim(),

            RecordedById = farmOwnerId,

            CreatedAt = DateTime.Now
        };

        db.HealthChecks.Add(health);

        await db.SaveChangesAsync();

        return Ok(new
        {
            Message = "Health check recorded successfully.",
            HealthCheck = health
        });
    }
}