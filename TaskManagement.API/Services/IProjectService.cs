using TaskManagement.API.DTOs;

namespace TaskManagement.API.Services;

public interface IProjectService
{
    Task<List<ProjectDto>> GetAllProjectsAsync(int userId);
    Task<ProjectDto?> GetProjectByIdAsync(int id, int userId);
    Task<ProjectDto> CreateProjectAsync(CreateProjectDto createProjectDto);
    Task<bool> DeleteProjectAsync(int id, int userId);
}

