using AutoMapper;
using Microsoft.EntityFrameworkCore;
using TaskManagement.API.Constants;
using TaskManagement.API.Data;
using TaskManagement.API.DTOs;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Models;
using TaskEntity = TaskManagement.API.Models.Task;
using SystemTask = System.Threading.Tasks.Task;

namespace TaskManagement.API.Services;

public class TaskService : ITaskService
{
    private readonly ApplicationDbContext _context;
    private readonly IMapper _mapper;

    public TaskService(ApplicationDbContext context, IMapper mapper)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<List<TaskDto>> GetTasksByProjectIdAsync(int projectId, int userId)
    {
        await ValidateProjectOwnershipAsync(projectId, userId);

        var tasks = await GetTasksWithRelatedDataAsync(projectId);
        return tasks.Select(_mapper.Map<TaskDto>).ToList();
    }

    public async Task<TaskDto?> GetTaskByIdAsync(int id, int userId)
    {
        var task = await GetTaskWithRelatedDataAsync(id);
        
        if (task == null || !IsTaskOwnedByUser(task, userId))
            return null;

        return _mapper.Map<TaskDto>(task);
    }

    public async Task<TaskDto> CreateTaskAsync(CreateTaskDto createTaskDto, int userId)
    {
        ValidateCreateTaskDto(createTaskDto);
        
        var project = await GetProjectWithTasksAsync(createTaskDto.ProjectId, userId);
        ValidateProjectExists(project);
        ValidateTaskLimit(project);

        var task = CreateNewTask(createTaskDto, project.Id);
        await SaveTaskAsync(task);
        await RecordTaskCreationHistoryAsync(task.Id, userId);

        return _mapper.Map<TaskDto>(task);
    }

    public async Task<TaskDto> UpdateTaskAsync(int id, UpdateTaskDto updateTaskDto, int userId)
    {
        var task = await GetTaskWithRelatedDataAsync(id);
        ValidateTaskExistsAndOwnership(task, userId);

        var changes = CollectTaskChanges(task, updateTaskDto);
        
        if (!changes.Any())
            return _mapper.Map<TaskDto>(task);

        ApplyTaskChanges(task, changes);
        await RecordTaskChangesHistoryAsync(task.Id, changes, userId);
        await _context.SaveChangesAsync();

        return _mapper.Map<TaskDto>(task);
    }

    public async Task<bool> DeleteTaskAsync(int id, int userId)
    {
        var task = await GetTaskWithProjectAsync(id);
        
        if (task == null || !IsTaskOwnedByUser(task, userId))
            return false;

        _context.Tasks.Remove(task);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<CommentDto> AddCommentAsync(CreateCommentDto createCommentDto, int userId)
    {
        ValidateCreateCommentDto(createCommentDto);
        
        var task = await GetTaskWithProjectAsync(createCommentDto.TaskId);
        ValidateTaskExistsAndOwnership(task, userId);

        var comment = CreateComment(createCommentDto, userId);
        await SaveCommentAsync(comment);
        await RecordCommentHistoryAsync(task.Id, createCommentDto.Content, userId);

        return MapToCommentDto(comment);
    }

    #region Private Helper Methods

    private async SystemTask ValidateProjectOwnershipAsync(int projectId, int userId)
    {
        var projectExists = await _context.Projects
            .AnyAsync(p => p.Id == projectId && p.UserId == userId);

        if (!projectExists)
            throw new NotFoundException("Projeto", projectId);
    }

    private async Task<List<TaskEntity>> GetTasksWithRelatedDataAsync(int projectId)
    {
        return await _context.Tasks
            .Where(t => t.ProjectId == projectId)
            .Include(t => t.Comments)
            .Include(t => t.History)
            .ToListAsync();
    }

    private async Task<TaskEntity?> GetTaskWithRelatedDataAsync(int taskId)
    {
        return await _context.Tasks
            .Include(t => t.Project)
            .Include(t => t.Comments)
            .Include(t => t.History)
            .FirstOrDefaultAsync(t => t.Id == taskId);
    }

    private async Task<TaskEntity?> GetTaskWithProjectAsync(int taskId)
    {
        return await _context.Tasks
            .Include(t => t.Project)
            .FirstOrDefaultAsync(t => t.Id == taskId);
    }

    private async Task<Project?> GetProjectWithTasksAsync(int projectId, int userId)
    {
        return await _context.Projects
            .Include(p => p.Tasks)
            .FirstOrDefaultAsync(p => p.Id == projectId && p.UserId == userId);
    }

    private static bool IsTaskOwnedByUser(TaskEntity task, int userId)
    {
        return task.Project.UserId == userId;
    }

    private static void ValidateCreateTaskDto(CreateTaskDto dto)
    {
        if (dto == null)
            throw new ArgumentNullException(nameof(dto));

        if (string.IsNullOrWhiteSpace(dto.Title))
            throw new BusinessException("O título da tarefa é obrigatório.");
    }

    private static void ValidateProjectExists(Project? project)
    {
        if (project == null)
            throw new NotFoundException("Projeto não encontrado ou não pertence ao usuário.");
    }

    private static void ValidateTaskLimit(Project project)
    {
        if (project.Tasks.Count >= BusinessConstants.MaxTasksPerProject)
        {
            throw new BusinessException(
                $"O projeto atingiu o limite máximo de {BusinessConstants.MaxTasksPerProject} tarefas.");
        }
    }

    private static TaskEntity CreateNewTask(CreateTaskDto dto, int projectId)
    {
        return new TaskEntity
        {
            Title = dto.Title,
            Description = dto.Description,
            DueDate = dto.DueDate,
            Priority = dto.Priority,
            Status = TaskStatusEnum.Pending,
            ProjectId = projectId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    private async SystemTask SaveTaskAsync(TaskEntity task)
    {
        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();
    }

    private async SystemTask RecordTaskCreationHistoryAsync(int taskId, int userId)
    {
        await RecordTaskHistoryAsync(
            taskId, 
            "Status", 
            null, 
            TaskStatusEnum.Pending.ToString(), 
            userId);
    }

    private static void ValidateTaskExistsAndOwnership(TaskEntity? task, int userId)
    {
        if (task == null || !IsTaskOwnedByUser(task, userId))
            throw new NotFoundException("Tarefa não encontrada ou não pertence ao usuário.");
    }

    private static List<(string Field, string OldValue, string NewValue)> CollectTaskChanges(
        TaskEntity task, 
        UpdateTaskDto updateDto)
    {
        var changes = new List<(string, string, string)>();

        if (ShouldUpdateField(updateDto.Title, task.Title))
            changes.Add(("Title", task.Title, updateDto.Title!));

        if (ShouldUpdateField(updateDto.Description, task.Description))
            changes.Add(("Description", task.Description, updateDto.Description!));

        if (updateDto.DueDate.HasValue && updateDto.DueDate.Value != task.DueDate)
            changes.Add(("DueDate", task.DueDate.ToString(), updateDto.DueDate.Value.ToString()));

        if (updateDto.Status.HasValue && updateDto.Status.Value != task.Status)
            changes.Add(("Status", task.Status.ToString(), updateDto.Status.Value.ToString()));

        return changes;
    }

    private static bool ShouldUpdateField(string? newValue, string currentValue)
    {
        return !string.IsNullOrWhiteSpace(newValue) && newValue != currentValue;
    }

    private static void ApplyTaskChanges(TaskEntity task, List<(string Field, string OldValue, string NewValue)> changes)
    {
        foreach (var (field, _, newValue) in changes)
        {
            switch (field)
            {
                case "Title":
                    task.Title = newValue;
                    break;
                case "Description":
                    task.Description = newValue;
                    break;
                case "DueDate":
                    if (DateTime.TryParse(newValue, out var dueDate))
                        task.DueDate = dueDate;
                    break;
                case "Status":
                    if (Enum.TryParse<TaskStatusEnum>(newValue, out var status))
                        task.Status = status;
                    break;
            }
        }

        task.UpdatedAt = DateTime.UtcNow;
    }

    private async SystemTask RecordTaskChangesHistoryAsync(
        int taskId, 
        List<(string Field, string OldValue, string NewValue)> changes, 
        int userId)
    {
        foreach (var (field, oldValue, newValue) in changes)
        {
            await RecordTaskHistoryAsync(taskId, field, oldValue, newValue, userId);
        }
    }

    private static void ValidateCreateCommentDto(CreateCommentDto dto)
    {
        if (dto == null)
            throw new ArgumentNullException(nameof(dto));

        if (string.IsNullOrWhiteSpace(dto.Content))
            throw new BusinessException("O conteúdo do comentário é obrigatório.");
    }

    private static Comment CreateComment(CreateCommentDto dto, int userId)
    {
        return new Comment
        {
            Content = dto.Content,
            TaskId = dto.TaskId,
            UserId = userId,
            CreatedAt = DateTime.UtcNow
        };
    }

    private async SystemTask SaveCommentAsync(Comment comment)
    {
        _context.Comments.Add(comment);
        await _context.SaveChangesAsync();
    }

    private async SystemTask RecordCommentHistoryAsync(int taskId, string commentContent, int userId)
    {
        await RecordTaskHistoryAsync(
            taskId, 
            "Comment", 
            null, 
            $"Comentário adicionado: {commentContent}", 
            userId);
    }

    private static CommentDto MapToCommentDto(Comment comment)
    {
        return new CommentDto
        {
            Id = comment.Id,
            Content = comment.Content,
            TaskId = comment.TaskId,
            UserId = comment.UserId,
            CreatedAt = comment.CreatedAt
        };
    }

    private async SystemTask RecordTaskHistoryAsync(
        int taskId, 
        string fieldChanged, 
        string? oldValue, 
        string newValue, 
        int userId)
    {
        var history = new TaskHistory
        {
            TaskId = taskId,
            FieldChanged = fieldChanged,
            OldValue = oldValue ?? string.Empty,
            NewValue = newValue,
            ChangedByUserId = userId,
            ChangedAt = DateTime.UtcNow
        };

        _context.TaskHistories.Add(history);
        await _context.SaveChangesAsync();
    }

    #endregion
}

