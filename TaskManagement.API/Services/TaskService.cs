using AutoMapper;
using Microsoft.EntityFrameworkCore;
using TaskManagement.API.Data;
using TaskManagement.API.DTOs;
using TaskManagement.API.Models;
using TaskEntity = TaskManagement.API.Models.Task;
using SystemTask = System.Threading.Tasks.Task;

namespace TaskManagement.API.Services;

public class TaskService : ITaskService
{
    private readonly ApplicationDbContext _context;
    private readonly IMapper _mapper;
    private const int MAX_TASKS_PER_PROJECT = 20;

    public TaskService(ApplicationDbContext context, IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<List<TaskDto>> GetTasksByProjectIdAsync(int projectId, int userId)
    {
        // Verificar se o projeto pertence ao usuário
        var project = await _context.Projects
            .FirstOrDefaultAsync(p => p.Id == projectId && p.UserId == userId);

        if (project == null)
            return new List<TaskDto>();

        var tasks = await _context.Tasks
            .Where(t => t.ProjectId == projectId)
            .Include(t => t.Comments)
            .Include(t => t.History)
            .ToListAsync();

        return tasks.Select(t => _mapper.Map<TaskDto>(t)).ToList();
    }

    public async Task<TaskDto?> GetTaskByIdAsync(int id, int userId)
    {
        var task = await _context.Tasks
            .Include(t => t.Project)
            .Include(t => t.Comments)
            .Include(t => t.History)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (task == null || task.Project.UserId != userId)
            return null;

        return _mapper.Map<TaskDto>(task);
    }

    public async Task<TaskDto> CreateTaskAsync(CreateTaskDto createTaskDto, int userId)
    {
        // Verificar se o projeto pertence ao usuário
        var project = await _context.Projects
            .Include(p => p.Tasks)
            .FirstOrDefaultAsync(p => p.Id == createTaskDto.ProjectId && p.UserId == userId);

        if (project == null)
            throw new InvalidOperationException("Projeto não encontrado ou não pertence ao usuário.");

        // Verificar limite de tarefas
        if (project.Tasks.Count >= MAX_TASKS_PER_PROJECT)
        {
            throw new InvalidOperationException(
                $"O projeto atingiu o limite máximo de {MAX_TASKS_PER_PROJECT} tarefas.");
        }

        var task = new TaskEntity
        {
            Title = createTaskDto.Title,
            Description = createTaskDto.Description,
            DueDate = createTaskDto.DueDate,
            Priority = createTaskDto.Priority,
            Status = TaskStatusEnum.Pending,
            ProjectId = createTaskDto.ProjectId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        // Registrar histórico de criação
        await RecordTaskHistoryAsync(task.Id, "Status", null, TaskStatusEnum.Pending.ToString(), userId);

        return _mapper.Map<TaskDto>(task);
    }

    public async Task<TaskDto> UpdateTaskAsync(int id, UpdateTaskDto updateTaskDto, int userId)
    {
        var task = await _context.Tasks
            .Include(t => t.Project)
            .Include(t => t.Comments)
            .Include(t => t.History)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (task == null || task.Project.UserId != userId)
            throw new InvalidOperationException("Tarefa não encontrada ou não pertence ao usuário.");

        // Não permitir alteração de prioridade
        // (já que não está no UpdateTaskDto, mas vamos garantir)

        var changes = new List<(string field, string oldValue, string newValue)>();

        if (updateTaskDto.Title != null && updateTaskDto.Title != task.Title)
        {
            changes.Add(("Title", task.Title, updateTaskDto.Title));
            task.Title = updateTaskDto.Title;
        }

        if (updateTaskDto.Description != null && updateTaskDto.Description != task.Description)
        {
            changes.Add(("Description", task.Description, updateTaskDto.Description));
            task.Description = updateTaskDto.Description;
        }

        if (updateTaskDto.DueDate.HasValue && updateTaskDto.DueDate.Value != task.DueDate)
        {
            changes.Add(("DueDate", task.DueDate.ToString(), updateTaskDto.DueDate.Value.ToString()));
            task.DueDate = updateTaskDto.DueDate.Value;
        }

        if (updateTaskDto.Status.HasValue && updateTaskDto.Status.Value != task.Status)
        {
            changes.Add(("Status", task.Status.ToString(), updateTaskDto.Status.Value.ToString()));
            task.Status = updateTaskDto.Status.Value;
        }

        if (changes.Any())
        {
            task.UpdatedAt = DateTime.UtcNow;

            // Registrar histórico de alterações
            foreach (var change in changes)
            {
                await RecordTaskHistoryAsync(task.Id, change.field, change.oldValue, change.newValue, userId);
            }

            await _context.SaveChangesAsync();
        }

        return _mapper.Map<TaskDto>(task);
    }

    public async Task<bool> DeleteTaskAsync(int id, int userId)
    {
        var task = await _context.Tasks
            .Include(t => t.Project)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (task == null || task.Project.UserId != userId)
            return false;

        _context.Tasks.Remove(task);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<CommentDto> AddCommentAsync(CreateCommentDto createCommentDto, int userId)
    {
        var task = await _context.Tasks
            .Include(t => t.Project)
            .FirstOrDefaultAsync(t => t.Id == createCommentDto.TaskId);

        if (task == null || task.Project.UserId != userId)
            throw new InvalidOperationException("Tarefa não encontrada ou não pertence ao usuário.");

        var comment = new Comment
        {
            Content = createCommentDto.Content,
            TaskId = createCommentDto.TaskId,
            UserId = userId,
            CreatedAt = DateTime.UtcNow
        };

        _context.Comments.Add(comment);
        await _context.SaveChangesAsync();

        // Registrar no histórico
        await RecordTaskHistoryAsync(task.Id, "Comment", null, $"Comentário adicionado: {createCommentDto.Content}", userId);

        return new CommentDto
        {
            Id = comment.Id,
            Content = comment.Content,
            TaskId = comment.TaskId,
            UserId = comment.UserId,
            CreatedAt = comment.CreatedAt
        };
    }

    private async SystemTask RecordTaskHistoryAsync(int taskId, string fieldChanged, string? oldValue, string newValue, int userId)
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
}

