using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureVideoStreaming.Data.Context;
using SecureVideoStreaming.Services.Cryptography.Interfaces;

namespace SecureVideoStreaming.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class HealthController : ControllerBase
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly IKeyManagementService _keyManagementService;

        public HealthController(ApplicationDbContext dbContext, IKeyManagementService keyManagementService)
        {
            _dbContext = dbContext;
            _keyManagementService = keyManagementService;
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            var dbHealthy = await CheckDatabaseAsync();
            var keysHealthy = _keyManagementService.ServerKeysExist();
            var keysBackedUp = _keyManagementService.BackupsExist();

            var overallHealthy = dbHealthy && keysHealthy;

            var response = new
            {
                status = overallHealthy ? "healthy" : "degraded",
                timestamp = DateTime.UtcNow,
                version = "1.0.0",
                components = new
                {
                    database = new { status = dbHealthy ? "healthy" : "unavailable" },
                    serverKeys = new { status = keysHealthy ? "healthy" : "missing" },
                    keyBackup = new { status = keysBackedUp ? "available" : "unavailable" }
                }
            };

            return overallHealthy ? Ok(response) : StatusCode(503, response);
        }

        private async Task<bool> CheckDatabaseAsync()
        {
            try
            {
                await _dbContext.Database.ExecuteSqlRawAsync("SELECT 1");
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
