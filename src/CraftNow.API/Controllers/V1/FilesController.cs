using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CraftNow.API.Controllers.V1;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class FilesController : ControllerBase
{
    private readonly IWebHostEnvironment _env;

    public FilesController(IWebHostEnvironment env) => _env = env;

    [HttpPost("upload")]
    public async Task<ActionResult> Upload([FromForm] IFormFile file, [FromQuery] string type = "jobs")
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { error = "No file provided." });

        if (file.Length > 5 * 1024 * 1024)
            return BadRequest(new { error = "File size exceeds 5MB limit." });

        var allowedTypes = new[] { "profiles", "jobs", "verifications", "portfolio" };
        if (!allowedTypes.Contains(type))
            return BadRequest(new { error = "Type must be 'profiles', 'jobs', 'verifications', or 'portfolio'." });

        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp", ".pdf" };
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(ext))
            return BadRequest(new { error = "Only jpg, jpeg, png, webp, and pdf files are allowed." });

        var fileName = $"{Guid.NewGuid()}{ext}";
        var uploadPath = Path.Combine(_env.WebRootPath, "uploads", type);
        Directory.CreateDirectory(uploadPath);

        var filePath = Path.Combine(uploadPath, fileName);
        using var stream = new FileStream(filePath, FileMode.Create);
        await file.CopyToAsync(stream);

        var url = $"{Request.Scheme}://{Request.Host}/uploads/{type}/{fileName}";
        return Ok(new { url });
    }
}
