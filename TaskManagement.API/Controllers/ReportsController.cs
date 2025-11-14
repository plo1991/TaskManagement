using Microsoft.AspNetCore.Mvc;
using TaskManagement.API.DTOs;
using TaskManagement.API.Services;

namespace TaskManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    /// <summary>
    /// Gera relatório de desempenho (apenas para gerentes)
    /// </summary>
    [HttpGet("performance/user/{userId}")]
    public async Task<ActionResult<List<PerformanceReportDto>>> GetPerformanceReport(int userId)
    {
        try
        {
            var reports = await _reportService.GetPerformanceReportAsync(userId);
            return Ok(reports);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { message = ex.Message });
        }
    }
}

