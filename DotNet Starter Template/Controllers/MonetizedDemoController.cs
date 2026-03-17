using Microsoft.AspNetCore.Mvc;

namespace DotNet_Starter_Template.Controllers
{
    
    [ApiController]
    [Route("api/monetized")]
    public class MonetizedDemoController : ControllerBase
    {
        [HttpGet("data")]
        public IActionResult GetData()
        {
            return Ok(new
            {
                message = "Monetized data response from gateway.",
                timestampUtc = DateTime.UtcNow
            });
        }
    }
}

