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

public class TaskServiceTests
{
    private readonly ApplicationDbContext _context;
    private readonly IMapper _mapper;
    private readonly TaskService _service;

    public TaskServiceTests()
    {
        _context = TestDbContextFactory.CreateInMemoryContext();
        
        var config = new MapperConfiguration(cfg => cfg.AddProfile<API.Mapping.MappingProfile>());
        _mapper = config.CreateMapper();
        
        _service = new TaskService(_context, _mapper);
    }

    [Fact]
    public async SystemTask CreateTaskAsync_ShouldCreateTask()
    {
        // Arrange
        var userId = 1;
        var project = new Project { Name = "Test Project", Description = "Test", UserId = userId };
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        var createDto = new CreateTaskDto
        {
            Title = "New Task",
            Description = "Task Description",
            DueDate = DateTime.UtcNow.AddDays(7),
            Priority = TaskPriority.High,
            ProjectId = project.Id
        };

        // Act
        var result = await _service.CreateTaskAsync(createDto, userId);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().BeGreaterThan(0);
        result.Title.Should().Be("New Task");
        result.Priority.Should().Be(TaskPriority.High);
        result.Status.Should().Be(TaskStatusEnum.Pending);
    }

    [Fact]
    public async SystemTask CreateTaskAsync_ShouldThrowException_WhenProjectLimitReached()
    {
        // Arrange
        var userId = 1;
        var project = new Project { Name = "Test Project", Description = "Test", UserId = userId };
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        // Adicionar 20 tarefas (limite máximo)
        for (int i = 0; i < 20; i++)
        {
            var task = new TaskEntity
            {
                Title = $"Task {i}",
                Description = "Test",
                DueDate = DateTime.UtcNow.AddDays(1),
                Priority = TaskPriority.Medium,
                Status = TaskStatusEnum.Pending,
                ProjectId = project.Id
            };
            _context.Tasks.Add(task);
        }
        await _context.SaveChangesAsync();

        var createDto = new CreateTaskDto
        {
            Title = "Task 21",
            Description = "Should fail",
            DueDate = DateTime.UtcNow.AddDays(7),
            Priority = TaskPriority.Medium,
            ProjectId = project.Id
        };

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateTaskAsync(createDto, userId));
    }

    [Fact]
    public async SystemTask UpdateTaskAsync_ShouldUpdateTask_AndRecordHistory()
    {
        // Arrange
        var userId = 1;
        var project = new Project { Name = "Test Project", Description = "Test", UserId = userId };
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        var task = new TaskEntity
        {
            Title = "Original Title",
            Description = "Original Description",
            DueDate = DateTime.UtcNow.AddDays(7),
            Priority = TaskPriority.Medium,
            Status = TaskStatusEnum.Pending,
            ProjectId = project.Id
        };
        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        var updateDto = new UpdateTaskDto
        {
            Title = "Updated Title",
            Status = TaskStatusEnum.InProgress
        };

        // Act
        var result = await _service.UpdateTaskAsync(task.Id, updateDto, userId);

        // Assert
        result.Title.Should().Be("Updated Title");
        result.Status.Should().Be(TaskStatusEnum.InProgress);

        var history = await _context.TaskHistories
            .Where(h => h.TaskId == task.Id)
            .ToListAsync();
        
        history.Should().HaveCountGreaterThan(0);
        history.Should().Contain(h => h.FieldChanged == "Title");
        history.Should().Contain(h => h.FieldChanged == "Status");
    }

    [Fact]
    public async SystemTask UpdateTaskAsync_ShouldNotAllowPriorityChange()
    {
        // Arrange
        var userId = 1;
        var project = new Project { Name = "Test Project", Description = "Test", UserId = userId };
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        var task = new TaskEntity
        {
            Title = "Test Task",
            Description = "Test",
            DueDate = DateTime.UtcNow.AddDays(7),
            Priority = TaskPriority.High,
            Status = TaskStatusEnum.Pending,
            ProjectId = project.Id
        };
        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        // Note: UpdateTaskDto não tem campo Priority, então não pode ser alterado
        var updateDto = new UpdateTaskDto
        {
            Title = "Updated Title"
        };

        // Act
        var result = await _service.UpdateTaskAsync(task.Id, updateDto, userId);

        // Assert
        result.Priority.Should().Be(TaskPriority.High); // Prioridade não muda
    }

    [Fact]
    public async SystemTask DeleteTaskAsync_ShouldDeleteTask()
    {
        // Arrange
        var userId = 1;
        var project = new Project { Name = "Test Project", Description = "Test", UserId = userId };
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        var task = new TaskEntity
        {
            Title = "Task to Delete",
            Description = "Test",
            DueDate = DateTime.UtcNow.AddDays(7),
            Priority = TaskPriority.Medium,
            Status = TaskStatusEnum.Pending,
            ProjectId = project.Id
        };
        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.DeleteTaskAsync(task.Id, userId);

        // Assert
        result.Should().BeTrue();
        var taskInDb = await _context.Tasks.FindAsync(task.Id);
        taskInDb.Should().BeNull();
    }

    [Fact]
    public async SystemTask AddCommentAsync_ShouldAddComment_AndRecordHistory()
    {
        // Arrange
        var userId = 1;
        var project = new Project { Name = "Test Project", Description = "Test", UserId = userId };
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        var task = new TaskEntity
        {
            Title = "Test Task",
            Description = "Test",
            DueDate = DateTime.UtcNow.AddDays(7),
            Priority = TaskPriority.Medium,
            Status = TaskStatusEnum.Pending,
            ProjectId = project.Id
        };
        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        var commentDto = new CreateCommentDto
        {
            Content = "This is a comment",
            TaskId = task.Id,
            UserId = userId
        };

        // Act
        var result = await _service.AddCommentAsync(commentDto, userId);

        // Assert
        result.Should().NotBeNull();
        result.Content.Should().Be("This is a comment");

        var commentInDb = await _context.Comments.FindAsync(result.Id);
        commentInDb.Should().NotBeNull();

        var history = await _context.TaskHistories
            .Where(h => h.TaskId == task.Id && h.FieldChanged == "Comment")
            .FirstOrDefaultAsync();
        
        history.Should().NotBeNull();
    }

    [Fact]
    public async SystemTask GetTasksByProjectIdAsync_ShouldReturnOnlyTasksFromProject()
    {
        // Arrange
        var userId = 1;
        var project1 = new Project { Name = "Project 1", Description = "Test", UserId = userId };
        var project2 = new Project { Name = "Project 2", Description = "Test", UserId = userId };
        _context.Projects.AddRange(project1, project2);
        await _context.SaveChangesAsync();

        var task1 = new TaskEntity
        {
            Title = "Task 1",
            Description = "Test",
            DueDate = DateTime.UtcNow.AddDays(7),
            Priority = TaskPriority.Medium,
            Status = TaskStatusEnum.Pending,
            ProjectId = project1.Id
        };
        var task2 = new TaskEntity
        {
            Title = "Task 2",
            Description = "Test",
            DueDate = DateTime.UtcNow.AddDays(7),
            Priority = TaskPriority.Medium,
            Status = TaskStatusEnum.Pending,
            ProjectId = project1.Id
        };
        var task3 = new TaskEntity
        {
            Title = "Task 3",
            Description = "Test",
            DueDate = DateTime.UtcNow.AddDays(7),
            Priority = TaskPriority.Medium,
            Status = TaskStatusEnum.Pending,
            ProjectId = project2.Id
        };
        _context.Tasks.AddRange(task1, task2, task3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetTasksByProjectIdAsync(project1.Id, userId);

        // Assert
        result.Should().HaveCount(2);
        result.Should().OnlyContain(t => t.ProjectId == project1.Id);
    }
}

