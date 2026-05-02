using DotNetClient.Models;
using DotNetClient.Services;
using Microsoft.AspNetCore.Mvc;

namespace DotNetClient.Controllers;

[ApiController]
[Route("poe")]
public sealed class PoEController(AIEngineService aiEngineService) : ControllerBase
{
    [HttpPost("analyze")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(AnalyzePoeResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AnalyzePoeResponse>> Analyze(IFormFile file)
    {
        if (file.Length == 0)
        {
            return BadRequest(new { message = "Uploaded file is empty." });
        }

        await using var stream = file.OpenReadStream();
        var result = await aiEngineService.AnalyzeImageAsync(stream, file.FileName);
        return Ok(result);
    }
}
