using Microsoft.EntityFrameworkCore;
using TaskManagement.API.Data;
using TaskManagement.API.DTOs;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Helpers;
using TaskManagement.API.Models;
using SystemTask = System.Threading.Tasks.Task;

namespace TaskManagement.API.Services;

public class ProjectService : IProjectService
{
    private readonly ApplicationDbContext _context;

    public ProjectService(ApplicationDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public async Task<List<ProjectDto>> GetAllProjectsAsync(int userId)
    {
        var projects = await GetUserProjectsAsync(userId);
        return projects.Select(ProjectDtoMapper.ToDto).ToList();
    }

    public async Task<ProjectDto?> GetProjectByIdAsync(int id, int userId)
    {
        var project = await GetProjectWithTasksAsync(id, userId);
        return project == null ? null : ProjectDtoMapper.ToDto(project);
    }

    public async Task<ProjectDto> CreateProjectAsync(CreateProjectDto createProjectDto)
    {
        ValidateCreateProjectDto(createProjectDto);

        var project = CreateNewProject(createProjectDto);
        await SaveProjectAsync(project);

        return ProjectDtoMapper.ToDto(project);
    }

    public async Task<bool> DeleteProjectAsync(int id, int userId)
    {
        var project = await GetProjectWithTasksAsync(id, userId);
        
        if (project == null)
            return false;

        ValidateNoPendingTasks(project);
        await DeleteProjectAsync(project);
        
        return true;
    }

    #region Private Helper Methods

    private async Task<List<Project>> GetUserProjectsAsync(int userId)
    {
        return await _context.Projects
            .Where(p => p.UserId == userId)
            .Include(p => p.Tasks)
            .ToListAsync();
    }

    private async Task<Project?> GetProjectWithTasksAsync(int id, int userId)
    {
        return await _context.Projects
            .Where(p => p.Id == id && p.UserId == userId)
            .Include(p => p.Tasks)
            .FirstOrDefaultAsync();
    }

    private static void ValidateCreateProjectDto(CreateProjectDto dto)
    {
        if (dto == null)
            throw new ArgumentNullException(nameof(dto));

        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new BusinessException("O nome do projeto é obrigatório.");
    }

    private static Project CreateNewProject(CreateProjectDto dto)
    {
        return new Project
        {
            Name = dto.Name,
            Description = dto.Description ?? string.Empty,
            UserId = dto.UserId,
            CreatedAt = DateTime.UtcNow
        };
    }

    private async SystemTask SaveProjectAsync(Project project)
    {
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();
    }

    private static void ValidateNoPendingTasks(Project project)
    {
        var hasPendingTasks = project.Tasks.Any(t => t.Status == TaskStatusEnum.Pending);
        
        if (hasPendingTasks)
        {
            throw new BusinessException(
                "Não é possível remover um projeto que possui tarefas pendentes. " +
                "Conclua ou remova as tarefas pendentes primeiro.");
        }
    }

    private async SystemTask DeleteProjectAsync(Project project)
    {
        _context.Projects.Remove(project);
        await _context.SaveChangesAsync();
    }

    #endregion
}

