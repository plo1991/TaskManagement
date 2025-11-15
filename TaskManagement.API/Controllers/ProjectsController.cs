using Microsoft.AspNetCore.Mvc;
using TaskManagement.API.DTOs;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Services;

namespace TaskManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProjectsController : ControllerBase
{
    private readonly IProjectService _projectService;

    public ProjectsController(IProjectService projectService)
    {
        _projectService = projectService;
    }

    /// <summary>
    /// Lista todos os projetos do usuário
    /// </summary>
    [HttpGet("user/{userId}")]
    public async Task<ActionResult<List<ProjectDto>>> GetProjects(int userId)
    {
        var projects = await _projectService.GetAllProjectsAsync(userId);
        return Ok(projects);
    }

    /// <summary>
    /// Obtém um projeto específico por ID
    /// </summary>
    [HttpGet("{id}/user/{userId}")]
    public async Task<ActionResult<ProjectDto>> GetProject(int id, int userId)
    {
        var project = await _projectService.GetProjectByIdAsync(id, userId);
        if (project == null)
            return NotFound();

        return Ok(project);
    }

    /// <summary>
    /// Cria um novo projeto
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<ProjectDto>> CreateProject([FromBody] CreateProjectDto createProjectDto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var project = await _projectService.CreateProjectAsync(createProjectDto);
        return CreatedAtAction(nameof(GetProject), new { id = project.Id, userId = project.UserId }, project);
    }

    /// <summary>
    /// Remove um projeto (não permite se houver tarefas pendentes)
    /// </summary>
    [HttpDelete("{id}/user/{userId}")]
    public async Task<IActionResult> DeleteProject(int id, int userId)
    {
        try
        {
            var result = await _projectService.DeleteProjectAsync(id, userId);
            if (!result)
                return NotFound();

            return NoContent();
        }
        catch (BusinessException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}

