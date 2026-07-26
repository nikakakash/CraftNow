using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using CraftNow.API.Infrastructure.Email;

namespace CraftNow.API.Controllers.V1;

[ApiController]
[Route("api/v1/[controller]")]
public class ContactController : ControllerBase
{
    private readonly IEmailSender _emailSender;
    private readonly ILogger<ContactController> _logger;

    public ContactController(IEmailSender emailSender, ILogger<ContactController> logger)
    {
        _emailSender = emailSender;
        _logger = logger;
    }

    /// <summary>
    /// Public contact form submission. Sends the message to the platform support email.
    /// Rate-limited to prevent spam.
    /// </summary>
    [HttpPost]
    [EnableRateLimiting("auth")] // reuse auth policy: 5/min/IP — generous for a contact form
    public async Task<IActionResult> Submit([FromBody] ContactFormRequest request, CancellationToken ct)
    {
        _logger.LogInformation(
            "Contact form from {Name} <{Email}>: {MessagePreview}",
            request.Name,
            request.Email,
            request.Message.Length > 80 ? request.Message[..80] + "..." : request.Message);

        await _emailSender.SendAsync(new EmailMessage
        {
            ToAddress = "craftnowteam@gmail.com",
            ToName = "CraftNow Support",
            Subject = $"[CraftNow Contact] from {request.Name.Replace("\r", "").Replace("\n", "")}",
            HtmlBody = $"""
                <h3>Contact form submission</h3>
                <p><strong>Name:</strong> {System.Net.WebUtility.HtmlEncode(request.Name)}</p>
                <p><strong>Email:</strong> {System.Net.WebUtility.HtmlEncode(request.Email)}</p>
                <hr/>
                <p>{System.Net.WebUtility.HtmlEncode(request.Message).Replace("\n", "<br/>")}</p>
                """,
            TextBody = $"Name: {request.Name}\nEmail: {request.Email}\n\n{request.Message}",
            Template = "contact-form",
        }, ct);

        return Ok(new { success = true });
    }
}

public sealed class ContactFormRequest
{
    [Required, MaxLength(100)]
    public required string Name { get; init; }

    [Required, EmailAddress, MaxLength(254)]
    public required string Email { get; init; }

    [Required, MaxLength(2000)]
    public required string Message { get; init; }
}
