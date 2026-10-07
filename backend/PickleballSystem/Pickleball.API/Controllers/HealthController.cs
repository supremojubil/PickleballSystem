using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Pickleball.API.Controllers {
    [Route("api/[controller]")]
    [ApiController]
    public class HealthController : ControllerBase {
        [HttpGet]
        public IActionResult Get() {
            return Ok(new { 
                status = true,
                message = "Pickleball System API is running."
            });
        }
    }
}