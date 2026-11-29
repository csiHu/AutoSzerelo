using AutoSzerelo.Api.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace AutoSzerelo.Api.Controllers;

[ApiController]
public class ErrorController : ControllerBase
{
    private readonly ILogger<ErrorController> _logger;

    public ErrorController(ILogger<ErrorController> logger)
    {
        _logger = logger;
    }

    [Route("/error")]
    [ApiExplorerSettings(IgnoreApi = true)]
    public IActionResult HandleError()
    {
        var feature = HttpContext.Features.Get<IExceptionHandlerFeature>();
        var exception = feature?.Error;

        switch (exception)
        {
            case EntityNotFoundException:
                _logger.LogWarning("Entity not found: {Message}", exception.Message);
                return NotFound();
            case InvalidOperationException:
                _logger.LogWarning("Invalid operation: {Message}", exception.Message);
                return BadRequest(exception.Message);
            default:
                _logger.LogError(exception, "Unhandled exception occurred: {Message}", exception?.Message);
                return Problem(detail: exception?.Message);
        }
    }
}