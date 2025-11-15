using TaskManagement.API.DTOs;
using TaskManagement.API.Models;

namespace TaskManagement.API.Helpers;

public static class ProjectDtoMapper
{
    public static ProjectDto ToDto(Project project)
    {
        return new ProjectDto
        {
            Id = project.Id,
            Name = project.Name,
            Description = project.Description,
            UserId = project.UserId,
            CreatedAt = project.CreatedAt,
            TaskCount = project.Tasks?.Count ?? 0
        };
    }
}

