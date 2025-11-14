using Microsoft.EntityFrameworkCore;
using TaskManagement.API.Data;
using TaskManagement.API.DTOs;
using TaskManagement.API.Models;

namespace TaskManagement.API.Services;

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _context;

    public ReportService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<PerformanceReportDto>> GetPerformanceReportAsync(int userId)
    {
        // Verificar se o usuário é gerente
        var user = await _context.Users.FindAsync(userId);
        if (user == null || user.Role != "Manager")
        {
            throw new UnauthorizedAccessException("Apenas usuários com função de gerente podem acessar relatórios.");
        }

        var thirtyDaysAgo = DateTime.UtcNow.AddDays(-30);
        var now = DateTime.UtcNow;

        var users = await _context.Users.ToListAsync();

        var reports = new List<PerformanceReportDto>();

        foreach (var u in users)
        {
            var completedTasks = await _context.Tasks
                .Where(t => t.Project.UserId == u.Id 
                    && t.Status == TaskStatusEnum.Completed 
                    && t.UpdatedAt >= thirtyDaysAgo 
                    && t.UpdatedAt <= now)
                .CountAsync();

            var totalTasks = await _context.Tasks
                .Where(t => t.Project.UserId == u.Id)
                .CountAsync();

            var averageCompletedTasks = totalTasks > 0 
                ? (double)completedTasks / 30.0 
                : 0.0;

            reports.Add(new PerformanceReportDto
            {
                UserId = u.Id,
                UserName = u.Name,
                AverageCompletedTasks = Math.Round(averageCompletedTasks, 2),
                TotalCompletedTasks = completedTasks,
                TotalTasks = totalTasks,
                PeriodStart = thirtyDaysAgo,
                PeriodEnd = now
            });
        }

        return reports;
    }
}

