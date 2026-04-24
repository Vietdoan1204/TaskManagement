using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TaskManagement.Data;
using TaskManagement.DTOs.Member;

namespace TaskManagement.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class MemberController : ControllerBase
    {
        private readonly AppDbContext _context;
        public MemberController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/member/project/{projectId}
        [HttpGet("project/{projectId}")]
        public async Task<IActionResult> GetProjectMembers(Guid projectId)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdClaim, out var userId)) return Unauthorized();

            var isMember = await _context.ProjectMembers
                .AnyAsync(pm => pm.ProjectId == projectId && pm.UserId == userId);

            if (!isMember) return Forbid("You are not allowed to watch this project.");

            var members = await _context.ProjectMembers
                .Where(pm => pm.ProjectId == projectId)
                .Include(pm => pm.User)
                .Select(pm => new {
                    pm.UserId,
                    UserName = pm.User.Name,
                    UserEmail = pm.User.Email,
                    Role = pm.Role,
                    JoinedAt = pm.CreatedAt
                })
                .ToListAsync();

            return Ok(members);
        }

        // PATCH: api/member/update-role
        [HttpPatch("update-role")]
        public async Task<IActionResult> UpdateMemberRole(UpdateMemberRoleRequest request)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdClaim, out var userId)) return Unauthorized();

            var project = await _context.Projects.FindAsync(request.ProjectId);
            if (project == null || project.OwnerId != userId)
                return Forbid("Chỉ chủ dự án mới có quyền thay đổi vai trò.");

            var membership = await _context.ProjectMembers
                .FirstOrDefaultAsync(pm => pm.ProjectId == request.ProjectId && pm.UserId == request.UserId);

            if (membership == null) return NotFound("Thành viên không tồn tại trong dự án.");

            membership.Role = request.Role;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Cập nhật quyền thành công", request.Role });
        }

        // DELETE: api/member/remove
        [HttpDelete("remove")]
        public async Task<IActionResult> RemoveMember(Guid projectId, Guid targetUserId)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdClaim, out var userId)) return Unauthorized();

            var project = await _context.Projects.FindAsync(projectId);
            if (project == null) return NotFound("Dự án không tồn tại.");

            if (project.OwnerId != userId && targetUserId != userId)
                return Forbid("Bạn không có quyền xóa thành viên này.");

            if (project.OwnerId == targetUserId)
                return BadRequest("Chủ dự án không thể tự rời khỏi hoặc bị xóa. Hãy chuyển nhượng dự án trước.");

            var membership = await _context.ProjectMembers
                .FirstOrDefaultAsync(pm => pm.ProjectId == projectId && pm.UserId == targetUserId);

            if (membership == null) return NotFound("Người dùng không thuộc dự án này.");

            _context.ProjectMembers.Remove(membership);
            await _context.SaveChangesAsync();

            return Ok(new { message = targetUserId == userId ? "Bạn đã rời dự án." : "Đã xóa thành viên khỏi dự án." });
        }
    }
}
