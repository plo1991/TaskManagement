using AutoMapper;
using Microsoft.EntityFrameworkCore;
using TaskManagement.API.Data;
using TaskManagement.API.DTOs;
using TaskManagement.API.Models;

namespace TaskManagement.API.Services;

public class ProjectService : IProjectService
{
    private readonly ApplicationDbContext _context;
    private readonly IMapper _mapper;

    public ProjectService(ApplicationDbContext context, IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<List<ProjectDto>> GetAllProjectsAsync(int userId)
    {
        var projects = await _context.Projects
            .Where(p => p.UserId == userId)
            .Include(p => p.Tasks)
            .ToListAsync();

        return projects.Select(p => new ProjectDto
        {
            Id = p.Id,
            Name = p.Name,
            Description = p.Description,
            UserId = p.UserId,
            CreatedAt = p.CreatedAt,
            TaskCount = p.Tasks.Count
        }).ToList();
    }

    public async Task<ProjectDto?> GetProjectByIdAsync(int id, int userId)
    {
        var project = await _context.Projects
            .Where(p => p.Id == id && p.UserId == userId)
            .Include(p => p.Tasks)
            .FirstOrDefaultAsync();

        if (project == null)
            return null;

        return new ProjectDto
        {
            Id = project.Id,
            Name = project.Name,
            Description = project.Description,
            UserId = project.UserId,
            CreatedAt = project.CreatedAt,
            TaskCount = project.Tasks.Count
        };
    }

    public async Task<ProjectDto> CreateProjectAsync(CreateProjectDto createProjectDto)
    {
        var project = new Project
        {
            Name = createProjectDto.Name,
            Description = createProjectDto.Description,
            UserId = createProjectDto.UserId,
            CreatedAt = DateTime.UtcNow
        };

        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        return new ProjectDto
        {
            Id = project.Id,
            Name = project.Name,
            Description = project.Description,
            UserId = project.UserId,
            CreatedAt = project.CreatedAt,
            TaskCount = 0
        };
    }

    public async Task<bool> DeleteProjectAsync(int id, int userId)
    {
        var project = await _context.Projects
            .Where(p => p.Id == id && p.UserId == userId)
            .Include(p => p.Tasks)
            .FirstOrDefaultAsync();

        if (project == null)
            return false;

        // Verificar se há tarefas pendentes
        var pendingTasks = project.Tasks.Any(t => t.Status == TaskStatusEnum.Pending);
        if (pendingTasks)
        {
            throw new InvalidOperationException(
                "Não é possível remover um projeto que possui tarefas pendentes. " +
                "Conclua ou remova as tarefas pendentes primeiro.");
        }

        _context.Projects.Remove(project);
        await _context.SaveChangesAsync();
        return true;
    }
}

