using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TaskManagement.API.Data;
using TaskManagement.API.Models;
using TaskManagement.API.Services;
using TaskManagement.Tests.Helpers;
using TaskEntity = TaskManagement.API.Models.Task;
using SystemTask = System.Threading.Tasks.Task;
using Xunit;

namespace TaskManagement.Tests.Services;

public class ReportServiceTests
{
    private readonly ApplicationDbContext _context;
    private readonly ReportService _service;

    public ReportServiceTests()
    {
        _context = TestDbContextFactory.CreateInMemoryContext();
        _service = new ReportService(_context);
    }

    [Fact]
    public async SystemTask GetPerformanceReportAsync_ShouldThrowException_WhenUserIsNotManager()
    {
        // Arrange
        var regularUserId = 2; // User role, not Manager

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _service.GetPerformanceReportAsync(regularUserId));
    }

    [Fact]
    public async SystemTask GetPerformanceReportAsync_ShouldReturnReport_WhenUserIsManager()
    {
        // Arrange
        var managerUserId = 1; // Manager role
        var regularUserId = 2;

        var project1 = new Project { Name = "Project 1", Description = "Test", UserId = regularUserId };
        var project2 = new Project { Name = "Project 2", Description = "Test", UserId = regularUserId };
        _context.Projects.AddRange(project1, project2);
        await _context.SaveChangesAsync();

        // Tarefas concluídas nos últimos 30 dias
        var completedTask1 = new TaskEntity
        {
            Title = "Completed Task 1",
            Description = "Test",
            DueDate = DateTime.UtcNow.AddDays(7),
            Priority = TaskPriority.Medium,
            Status = TaskStatusEnum.Completed,
            ProjectId = project1.Id,
            UpdatedAt = DateTime.UtcNow.AddDays(-10)
        };
        var completedTask2 = new TaskEntity
        {
            Title = "Completed Task 2",
            Description = "Test",
            DueDate = DateTime.UtcNow.AddDays(7),
            Priority = TaskPriority.Medium,
            Status = TaskStatusEnum.Completed,
            ProjectId = project1.Id,
            UpdatedAt = DateTime.UtcNow.AddDays(-5)
        };
        var pendingTask = new TaskEntity
        {
            Title = "Pending Task",
            Description = "Test",
            DueDate = DateTime.UtcNow.AddDays(7),
            Priority = TaskPriority.Medium,
            Status = TaskStatusEnum.Pending,
            ProjectId = project2.Id,
            UpdatedAt = DateTime.UtcNow.AddDays(-1)
        };

        _context.Tasks.AddRange(completedTask1, completedTask2, pendingTask);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetPerformanceReportAsync(managerUserId);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCountGreaterThan(0);
        
        var userReport = result.FirstOrDefault(r => r.UserId == regularUserId);
        userReport.Should().NotBeNull();
        userReport!.TotalCompletedTasks.Should().Be(2);
        userReport.TotalTasks.Should().Be(3);
    }
}

