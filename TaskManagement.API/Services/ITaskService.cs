using TaskManagement.API.DTOs;

namespace TaskManagement.API.Services;

public interface ITaskService
{
    Task<List<TaskDto>> GetTasksByProjectIdAsync(int projectId, int userId);
    Task<TaskDto?> GetTaskByIdAsync(int id, int userId);
    Task<TaskDto> CreateTaskAsync(CreateTaskDto createTaskDto, int userId);
    Task<TaskDto> UpdateTaskAsync(int id, UpdateTaskDto updateTaskDto, int userId);
    Task<bool> DeleteTaskAsync(int id, int userId);
    Task<CommentDto> AddCommentAsync(CreateCommentDto createCommentDto, int userId);
}

