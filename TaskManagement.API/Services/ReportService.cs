using Microsoft.EntityFrameworkCore;
using TaskManagement.API.Constants;
using TaskManagement.API.Data;
using TaskManagement.API.DTOs;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Models;
using SystemTask = System.Threading.Tasks.Task;

namespace TaskManagement.API.Services;

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _context;

    public ReportService(ApplicationDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public async Task<List<PerformanceReportDto>> GetPerformanceReportAsync(int userId)
    {
        ValidateManagerAccess(userId);

        var (periodStart, periodEnd) = GetReportPeriod();
        var users = await GetAllUsersAsync();
        var reports = await GeneratePerformanceReportsAsync(users, periodStart, periodEnd);

        return reports;
    }

    #region Private Helper Methods

    private async SystemTask ValidateManagerAccess(int userId)
    {
        var user = await _context.Users.FindAsync(userId);
        
        if (user == null || user.Role != "Manager")
        {
            throw new UnauthorizedAccessException(
                "Apenas usuários com função de gerente podem acessar relatórios.");
        }
    }

    private static (DateTime PeriodStart, DateTime PeriodEnd) GetReportPeriod()
    {
        var periodEnd = DateTime.UtcNow;
        var periodStart = periodEnd.AddDays(-BusinessConstants.PerformanceReportDays);
        
        return (periodStart, periodEnd);
    }

    private async Task<List<User>> GetAllUsersAsync()
    {
        return await _context.Users.ToListAsync();
    }

    private async Task<List<PerformanceReportDto>> GeneratePerformanceReportsAsync(
        List<User> users, 
        DateTime periodStart, 
        DateTime periodEnd)
    {
        var reports = new List<PerformanceReportDto>();

        foreach (var user in users)
        {
            var report = await GenerateUserPerformanceReportAsync(user, periodStart, periodEnd);
            reports.Add(report);
        }

        return reports;
    }

    private async Task<PerformanceReportDto> GenerateUserPerformanceReportAsync(
        User user, 
        DateTime periodStart, 
        DateTime periodEnd)
    {
        var completedTasks = await GetCompletedTasksCountAsync(user.Id, periodStart, periodEnd);
        var totalTasks = await GetTotalTasksCountAsync(user.Id);
        var averageCompletedTasks = CalculateAverageCompletedTasks(completedTasks);

        return new PerformanceReportDto
        {
            UserId = user.Id,
            UserName = user.Name,
            AverageCompletedTasks = averageCompletedTasks,
            TotalCompletedTasks = completedTasks,
            TotalTasks = totalTasks,
            PeriodStart = periodStart,
            PeriodEnd = periodEnd
        };
    }

    private async Task<int> GetCompletedTasksCountAsync(int userId, DateTime periodStart, DateTime periodEnd)
    {
        return await _context.Tasks
            .Where(t => t.Project.UserId == userId 
                && t.Status == TaskStatusEnum.Completed 
                && t.UpdatedAt >= periodStart 
                && t.UpdatedAt <= periodEnd)
            .CountAsync();
    }

    private async Task<int> GetTotalTasksCountAsync(int userId)
    {
        return await _context.Tasks
            .Where(t => t.Project.UserId == userId)
            .CountAsync();
    }

    private static double CalculateAverageCompletedTasks(int completedTasks)
    {
        return completedTasks > 0 
            ? Math.Round((double)completedTasks / BusinessConstants.PerformanceReportDays, 2) 
            : 0.0;
    }

    #endregion
}

