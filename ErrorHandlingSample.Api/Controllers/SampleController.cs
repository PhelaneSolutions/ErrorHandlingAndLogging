using Microsoft.AspNetCore.Mvc;

namespace ErrorHandlingSample.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SampleController : ControllerBase
{
    [HttpGet("ok")]
    public IActionResult OkExample()
    {
        var dto = new { Message = "Hello world", Time = DateTime.UtcNow };
        return Ok(dto);
    }

    [HttpGet("error")]
    public IActionResult ErrorExample()
    {
        throw new InvalidOperationException("This is an example unhandled exception");
    }

    [HttpGet("notfound")]
    public IActionResult NotFoundExample()
    {
        throw new ErrorHandlingSample.Api.Exceptions.NotFoundException("Sample entity not found");
    }

    [HttpGet("validation")]
    public IActionResult ValidationExample()
    {
        var errors = new Dictionary<string, string[]>
        {
            ["Name"] = new[] { "Name is required" },
            ["Age"] = new[] { "Age must be >= 0" }
        };
        throw new ErrorHandlingSample.Api.Exceptions.ValidationException(errors);
    }

    [HttpGet("result/{id}")]
    public ActionResult<Result<string>> ResultExample(int id)
    {
        if (id <= 0)
            return Result<string>.Fail("Id must be > 0");

        return Result<string>.Ok($"Value for {id}");
    }
}

public record Result<T>(bool IsSuccess, T? Value, string? Error)
{
    public static Result<T> Ok(T value) => new(true, value, null);
    public static Result<T> Fail(string error) => new(false, default, error);
}
