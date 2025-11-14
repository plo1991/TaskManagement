using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TaskManagement.API.Data;
using TaskManagement.API.DTOs;
using TaskManagement.API.Models;
using TaskManagement.API.Services;
using TaskManagement.Tests.Helpers;
using TaskEntity = TaskManagement.API.Models.Task;
using SystemTask = System.Threading.Tasks.Task;
using Xunit;

namespace TaskManagement.Tests.Services;

public class ProjectServiceTests
{
    private readonly ApplicationDbContext _context;
    private readonly IMapper _mapper;
    private readonly ProjectService _service;

    public ProjectServiceTests()
    {
        _context = TestDbContextFactory.CreateInMemoryContext();
        
        var config = new MapperConfiguration(cfg => cfg.AddProfile<API.Mapping.MappingProfile>());
        _mapper = config.CreateMapper();
        
        _service = new ProjectService(_context, _mapper);
    }

    [Fact]
    public async SystemTask GetAllProjectsAsync_ShouldReturnAllProjectsForUser()
    {
        // Arrange
        var userId = 1;
        var project1 = new Project { Name = "Project 1", Description = "Desc 1", UserId = userId };
        var project2 = new Project { Name = "Project 2", Description = "Desc 2", UserId = userId };
        var project3 = new Project { Name = "Project 3", Description = "Desc 3", UserId = 2 };
        
        _context.Projects.AddRange(project1, project2, project3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllProjectsAsync(userId);

        // Assert
        result.Should().HaveCount(2);
        result.Should().OnlyContain(p => p.UserId == userId);
    }

    [Fact]
    public async SystemTask GetProjectByIdAsync_ShouldReturnProject_WhenExists()
    {
        // Arrange
        var userId = 1;
        var project = new Project { Name = "Test Project", Description = "Test", UserId = userId };
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetProjectByIdAsync(project.Id, userId);

        // Assert
        result.Should().NotBeNull();
        result!.Name.Should().Be("Test Project");
    }

    [Fact]
    public async SystemTask GetProjectByIdAsync_ShouldReturnNull_WhenNotExists()
    {
        // Act
        var result = await _service.GetProjectByIdAsync(999, 1);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async SystemTask CreateProjectAsync_ShouldCreateProject()
    {
        // Arrange
        var createDto = new CreateProjectDto
        {
            Name = "New Project",
            Description = "New Description",
            UserId = 1
        };

        // Act
        var result = await _service.CreateProjectAsync(createDto);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().BeGreaterThan(0);
        result.Name.Should().Be("New Project");
        
        var projectInDb = await _context.Projects.FindAsync(result.Id);
        projectInDb.Should().NotBeNull();
    }

    [Fact]
    public async SystemTask DeleteProjectAsync_ShouldDeleteProject_WhenNoPendingTasks()
    {
        // Arrange
        var userId = 1;
        var project = new Project { Name = "Test Project", Description = "Test", UserId = userId };
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.DeleteProjectAsync(project.Id, userId);

        // Assert
        result.Should().BeTrue();
        var projectInDb = await _context.Projects.FindAsync(project.Id);
        projectInDb.Should().BeNull();
    }

    [Fact]
    public async SystemTask DeleteProjectAsync_ShouldThrowException_WhenHasPendingTasks()
    {
        // Arrange
        var userId = 1;
        var project = new Project { Name = "Test Project", Description = "Test", UserId = userId };
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        var task = new TaskEntity
        {
            Title = "Pending Task",
            Description = "Test",
            DueDate = DateTime.UtcNow.AddDays(1),
            Status = TaskStatusEnum.Pending,
            Priority = TaskPriority.Medium,
            ProjectId = project.Id
        };
        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.DeleteProjectAsync(project.Id, userId));
    }

    [Fact]
    public async SystemTask DeleteProjectAsync_ShouldAllowDelete_WhenOnlyCompletedTasks()
    {
        // Arrange
        var userId = 1;
        var project = new Project { Name = "Test Project", Description = "Test", UserId = userId };
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        var task = new TaskEntity
        {
            Title = "Completed Task",
            Description = "Test",
            DueDate = DateTime.UtcNow.AddDays(1),
            Status = TaskStatusEnum.Completed,
            Priority = TaskPriority.Medium,
            ProjectId = project.Id
        };
        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.DeleteProjectAsync(project.Id, userId);

        // Assert
        result.Should().BeTrue();
    }
}

