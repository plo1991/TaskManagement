using TaskManagement.API.DTOs;

namespace TaskManagement.API.Services;

public interface IReportService
{
    Task<List<PerformanceReportDto>> GetPerformanceReportAsync(int userId);
}

