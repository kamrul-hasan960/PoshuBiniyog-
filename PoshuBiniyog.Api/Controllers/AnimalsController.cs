using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoshuBiniyog.API.Data;
using PoshuBiniyog.Model.Models;

namespace PoshuBiniyog.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class AnimalsController(ApplicationDbContext db)
    : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAnimals()
    {
        var animals = await db.Animals
            .AsNoTracking()
            .OrderByDescending(x => x.Id)
            .ToListAsync();

        return Ok(animals);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetAnimal(int id)
    {
        var animal = await db.Animals
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (animal == null)
            return NotFound("Animal not found.");

        return Ok(animal);
    }

    [HttpGet("available")]
    public async Task<IActionResult> GetAvailableAnimals()
    {
        var animals = await db.Animals
            .AsNoTracking()
            .Where(x => x.Status == "Available")
            .OrderByDescending(x => x.Id)
            .ToListAsync();

        return Ok(animals);
    }

    [Authorize(Roles = "Administrator")]
    [HttpPost]
    public Task<IActionResult> AddAnimal(Animal animal)
    {
        return SaveAnimal(null, animal);
    }

    [Authorize(Roles = "Administrator")]
    [HttpPut("{id:int}")]
    public Task<IActionResult> UpdateAnimal(
        int id,
        Animal animal)
    {
        return SaveAnimal(id, animal);
    }

    private async Task<IActionResult> SaveAnimal(
        int? id,
        Animal input)
    {
        if (string.IsNullOrWhiteSpace(input.AnimalCode))
            return BadRequest("Animal code is required.");

        if (string.IsNullOrWhiteSpace(input.AnimalType))
            return BadRequest("Animal type is required.");

        if (input.PurchasePrice <= 0)
            return BadRequest("Invalid purchase price.");

        if (input.WeightInKg <= 0)
            return BadRequest("Weight must be greater than zero.");

        if (input.AgeInMonths < 0)
            return BadRequest("Invalid animal age.");

        if (input.EstimatedMonthlyCost < 0)
            return BadRequest("Invalid monthly cost.");

        var code = input.AnimalCode.Trim();

        var duplicate = await db.Animals
            .AnyAsync(x =>
                x.AnimalCode == code &&
                (!id.HasValue || x.Id != id.Value));

        if (duplicate)
            return Conflict("Animal code already exists.");

        if (input.FarmOwnerId.HasValue)
        {
            var ownerExists = await db.Users
                .AnyAsync(x =>
                    x.Id == input.FarmOwnerId &&
                    x.Role == "FarmOwner" &&
                    x.IsActive);

            if (!ownerExists)
                return BadRequest("Invalid farm owner.");
        }

        Animal animal;

        if (id.HasValue)
        {
            var existing = await db.Animals
                .FirstOrDefaultAsync(x => x.Id == id.Value);

            if (existing == null)
                return NotFound("Animal not found.");

            animal = existing;

            if (animal.Status == "Invested" &&
                animal.FarmOwnerId != input.FarmOwnerId)
            {
                return BadRequest(
                    "Cannot change farm owner during an active investment.");
            }
        }
        else
        {
            animal = new Animal
            {
                CreatedAt = DateTime.Now,
                Status = "Available"
            };

            db.Animals.Add(animal);
        }

        animal.AnimalCode = code;
        animal.AnimalType = input.AnimalType.Trim();
        animal.Breed = input.Breed;
        animal.Gender = input.Gender;
        animal.AgeInMonths = input.AgeInMonths;
        animal.WeightInKg = input.WeightInKg;
        animal.PurchasePrice = input.PurchasePrice;

        animal.EstimatedMonthlyCost =
            input.EstimatedMonthlyCost;

        animal.Description = input.Description;
        animal.ImagePath = input.ImagePath;
        animal.FarmOwnerId = input.FarmOwnerId;

        await db.SaveChangesAsync();

        return Ok(animal);
    }

    [Authorize(Roles = "Administrator")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteAnimal(int id)
    {
        var animal = await db.Animals
            .FirstOrDefaultAsync(x => x.Id == id);

        if (animal == null)
            return NotFound("Animal not found.");

        var hasInvestment = await db.Investments
            .AnyAsync(x => x.AnimalId == id);

        if (hasInvestment)
        {
            return BadRequest(
                "Animals with investment history cannot be deleted.");
        }

        db.Animals.Remove(animal);

        await db.SaveChangesAsync();

        return Ok(new
        {
            Message = "Animal deleted successfully."
        });
    }
}