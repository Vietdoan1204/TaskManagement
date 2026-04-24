using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TaskManagement.Data;
using TaskManagement.DTOs.Task;
using TaskManagement.Models;

namespace TaskManagement.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class TaskController : ControllerBase
    {
        private readonly AppDbContext _context;

        public TaskController(AppDbContext context)
        {
            _context = context;
        }

        // POST: api/task
        [HttpPost]
        public async Task<IActionResult> CreateTask (CreateTaskRequest request)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdClaim, out var userId)) return Unauthorized();

            var isMember = await _context.ProjectMembers
                .AnyAsync(pm => pm.ProjectId == request.ProjectId && pm.UserId == userId);

            if (!isMember) return Forbid("You are not allow to create new task");

            var task = new TaskItem
            {
                Id = Guid.NewGuid(),
                ProjectId = request.ProjectId,
                Title = request.Title,
                Description = request.Description,
                //Priority = request.Priority ?? "medium",
                Status = "todo",
                AssigneeId = request.AssigneeId,
                DueDate = request.DueDate,
                CreatedAt = DateTime.UtcNow
            };

            _context.Tasks.Add(task);
            await _context.SaveChangesAsync();

            return Ok(task);
        }

        //GET: api/task/project/{projectId}
        [HttpGet("project/{projectId}")]
        public async Task<IActionResult> GetProjectTasks(Guid projectId)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdClaim, out var userId)) return Unauthorized();

            var isMember = await _context.ProjectMembers
               .AnyAsync(pm => pm.ProjectId == projectId && pm.UserId == userId);

            if (!isMember) return Forbid("You are not allow to create new task");

            var tasks = await _context.Tasks
                .Where(t => t.ProjectId == projectId)
                .ToListAsync();

            return Ok(tasks);
        }

        //PATCH: api/task/{taskId}
        [HttpPatch("{taskId}")]
        public async Task<IActionResult> UpdateStatus( Guid taskId, UpdateTaskRequest request)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdClaim, out var userId)) return Unauthorized();

            var task = await _context.Tasks.FindAsync(taskId);
            if (task == null) return NotFound("Can not found!!!.");

            var isMember = await _context.ProjectMembers
               .AnyAsync(pm => pm.ProjectId == task.ProjectId && pm.UserId == userId);

            if (!isMember) return Forbid();

            task.Status = request.Status;
            await _context.SaveChangesAsync();

            return Ok(new { message = "oke", task.Status });
        }

        //DELETE: api/task/{taskId}
        [HttpDelete("{taskId}")]
        public async Task<IActionResult> DeleteTask (Guid taskId)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdClaim, out var userId)) return Unauthorized();

            var task = await _context.Tasks.Include(t => t.Project).FirstOrDefaultAsync(t => t.Id == taskId);
            if (task == null) return NotFound();

            if (task.Project.OwnerId != userId)
                return Forbid("Chỉ chủ dự án mới có quyền xóa Task.");

            _context.Tasks.Remove(task);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Đã xóa Task thành công." });
        }
    }
}
