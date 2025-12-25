using Microsoft.AspNetCore.Mvc;

namespace RivaAssessment.Controllers;

[ApiController]
[Route("api/test")]
public class TestController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            message = "Request passed credit and authentication checks"
        });
    }
}
