using Microsoft.AspNetCore.Mvc;
using TaskManagement.API.DTOs;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Services;

namespace TaskManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TasksController : ControllerBase
{
    private readonly ITaskService _taskService;

    public TasksController(ITaskService taskService)
    {
        _taskService = taskService;
    }

    /// <summary>
    /// Lista todas as tarefas de um projeto específico
    /// </summary>
    [HttpGet("project/{projectId}/user/{userId}")]
    public async Task<ActionResult<List<TaskDto>>> GetTasksByProject(int projectId, int userId)
    {
        var tasks = await _taskService.GetTasksByProjectIdAsync(projectId, userId);
        return Ok(tasks);
    }

    /// <summary>
    /// Obtém uma tarefa específica por ID
    /// </summary>
    [HttpGet("{id}/user/{userId}")]
    public async Task<ActionResult<TaskDto>> GetTask(int id, int userId)
    {
        var task = await _taskService.GetTaskByIdAsync(id, userId);
        if (task == null)
            return NotFound();

        return Ok(task);
    }

    /// <summary>
    /// Cria uma nova tarefa em um projeto
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<TaskDto>> CreateTask([FromBody] CreateTaskDto createTaskDto, [FromQuery] int userId)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var task = await _taskService.CreateTaskAsync(createTaskDto, userId);
            return CreatedAtAction(nameof(GetTask), new { id = task.Id, userId = userId }, task);
        }
        catch (BusinessException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Atualiza uma tarefa (status, detalhes, etc.)
    /// </summary>
    [HttpPut("{id}/user/{userId}")]
    public async Task<ActionResult<TaskDto>> UpdateTask(int id, int userId, [FromBody] UpdateTaskDto updateTaskDto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var task = await _taskService.UpdateTaskAsync(id, updateTaskDto, userId);
            return Ok(task);
        }
        catch (BusinessException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Remove uma tarefa
    /// </summary>
    [HttpDelete("{id}/user/{userId}")]
    public async Task<IActionResult> DeleteTask(int id, int userId)
    {
        var result = await _taskService.DeleteTaskAsync(id, userId);
        if (!result)
            return NotFound();

        return NoContent();
    }

    /// <summary>
    /// Adiciona um comentário a uma tarefa
    /// </summary>
    [HttpPost("comments")]
    public async Task<ActionResult<CommentDto>> AddComment([FromBody] CreateCommentDto createCommentDto, [FromQuery] int userId)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var comment = await _taskService.AddCommentAsync(createCommentDto, userId);
            return CreatedAtAction(nameof(GetTask), new { id = createCommentDto.TaskId, userId = userId }, comment);
        }
        catch (BusinessException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }
}

