using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoshuBiniyog.API.Data;

namespace PoshuBiniyog.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public sealed class UploadsController : ControllerBase
{
    private const long MaxFileSize = 5 * 1024 * 1024;
    private readonly ApplicationDbContext _db;
    private readonly IWebHostEnvironment _environment;

    public UploadsController(
        ApplicationDbContext db,
        IWebHostEnvironment environment)
    {
        _db = db;
        _environment = environment;
    }

    [HttpPost("{category}")]
    [RequestSizeLimit(MaxFileSize + 64 * 1024)]
    public async Task<IActionResult> Upload(
        string category,
        IFormFile file,
        [FromForm] int? investmentId)
    {
        if (file == null || file.Length == 0)
            return BadRequest("Select an image to upload.");

        if (file.Length > MaxFileSize)
            return BadRequest("Image size cannot exceed 5 MB.");

        var isAnimal = category.Equals("animals", StringComparison.OrdinalIgnoreCase);
        var isReceipt = category.Equals("receipts", StringComparison.OrdinalIgnoreCase);
        var isHealth = category.Equals("health-reports", StringComparison.OrdinalIgnoreCase);
        var isDeath = category.Equals("death-evidence", StringComparison.OrdinalIgnoreCase);

        if (!isAnimal && !isReceipt && !isHealth && !isDeath)
            return BadRequest("Unsupported upload category.");

        if (isAnimal && !User.IsInRole("Administrator"))
            return Forbid();

        if (!isAnimal && !User.IsInRole("FarmOwner"))
            return Forbid();

        if (!isAnimal)
        {
            if (!investmentId.HasValue || investmentId.Value <= 0)
                return BadRequest("A valid investment is required.");

            var ownsInvestment = await _db.Investments.AnyAsync(x =>
                x.Id == investmentId.Value &&
                x.Status == "Active" &&
                x.Animal.FarmOwnerId == _db.ViewerId);

            if (!ownsInvestment)
                return NotFound("Active investment not found for this farm.");
        }

        var extension = await DetectImageExtensionAsync(file);
        if (extension == null)
            return BadRequest("Only valid JPG, PNG and WEBP images are accepted.");

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var folder = Path.Combine(
            _environment.ContentRootPath,
            "App_Data",
            "uploads",
            category.ToLowerInvariant());

        Directory.CreateDirectory(folder);

        var fullPath = Path.Combine(folder, fileName);

        await using (var output = new FileStream(
            fullPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            81920,
            useAsync: true))
        {
            await file.CopyToAsync(output);
        }

        var publicPath = $"/media/{category.ToLowerInvariant()}/{fileName}";

        return Ok(new
        {
            Path = publicPath,
            FileName = fileName,
            ContentType = extension switch
            {
                ".jpg" => "image/jpeg",
                ".png" => "image/png",
                _ => "image/webp"
            }
        });
    }

    [HttpGet("{category}/{fileName}")]
    public async Task<IActionResult> GetImage(
        string category,
        string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName) ||
            fileName != Path.GetFileName(fileName) ||
            !Guid.TryParseExact(Path.GetFileNameWithoutExtension(fileName), "N", out _))
            return NotFound();

        var normalizedCategory = category.ToLowerInvariant();
        var relativePath = $"/media/{normalizedCategory}/{fileName}";

        var isAllowed = normalizedCategory switch
        {
            "animals" => await _db.Animals.AnyAsync(x => x.ImagePath == relativePath),
            "receipts" => await _db.AnimalExpenses.AnyAsync(x => x.ReceiptImagePath == relativePath),
            "health-reports" => await _db.HealthChecks.AnyAsync(x => x.ReportImagePath == relativePath),
            "death-evidence" => await _db.AnimalDeathReports.AnyAsync(x => x.EvidenceImagePath == relativePath),
            _ => false
        };

        if (!isAllowed)
            return NotFound();

        var fullPath = Path.Combine(
            _environment.ContentRootPath,
            "App_Data",
            "uploads",
            normalizedCategory,
            fileName);

        if (!System.IO.File.Exists(fullPath))
            return NotFound();

        var contentType = Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".jpg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "application/octet-stream"
        };

        return PhysicalFile(fullPath, contentType);
    }

    private static async Task<string?> DetectImageExtensionAsync(IFormFile file)
    {
        await using var stream = file.OpenReadStream();
        var header = new byte[12];
        var read = await stream.ReadAsync(header.AsMemory(0, header.Length));

        if (read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            return ".jpg";

        if (read >= 8 && header.Take(8).SequenceEqual(
            new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            return ".png";

        if (read >= 12 &&
            System.Text.Encoding.ASCII.GetString(header, 0, 4) == "RIFF" &&
            System.Text.Encoding.ASCII.GetString(header, 8, 4) == "WEBP")
            return ".webp";

        return null;
    }
}
