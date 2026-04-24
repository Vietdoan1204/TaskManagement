using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Data;
using System.Security.Claims;
using TaskManagement.Models;
using TaskManagement.DTOs.Invitation;

namespace TaskManagement.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class InvitationController : ControllerBase
    {
        private readonly AppDbContext _context;
        public InvitationController(AppDbContext context)
        {
            _context = context;
        }

        // POST: api/invitation/send
        [HttpPost("send")]
        public async Task<IActionResult> SendInvitation(SendInvitationRequest request)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdClaim, out var userId)) return Unauthorized();

            var project = await _context.Projects
                .FindAsync(request.ProjectId);
            if (project == null) return NotFound("Project not found");

            var isMember = await _context.ProjectMembers
                .AnyAsync(pm => pm.ProjectId == request.ProjectId && pm.UserId == userId);

            if (project.OwnerId != userId && !isMember) return Forbid("You are not allowed to invite users to this project");

            var existingUser = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == request.Email);
            if (existingUser != null)
            {
                var alreadyMember = await _context.ProjectMembers
                    .AnyAsync(pm => pm.ProjectId == request.ProjectId && pm.UserId == existingUser.Id);
                if (alreadyMember) return BadRequest("User is already a member of the project");
            }

            // Check for an existing pending invitation for this email and project
            var pendingInvite = await _context.Invitations
                .AnyAsync(i => i.ProjectId == request.ProjectId && i.Email == request.Email && i.Status == "pending");
            if (pendingInvite) return BadRequest("An invitation is already pending for this email");

            var invitation = new Invitation
            {
                Id = Guid.NewGuid(),
                ProjectId = request.ProjectId,
                InviterId = userId,
                Email = request.Email,
                Token = Guid.NewGuid().ToString(),
                ExpiresAt = DateTime.UtcNow.AddDays(7)
            };

            _context.Invitations.Add(invitation);
            await _context.SaveChangesAsync();

            // Note: Sending email is out of scope here. The token can be used in an invitation link.

            return Ok(new { message = "Invitation sent", invitation });
        }

        //GET: api/invitation/received
        [HttpGet("received")]
        public async Task<IActionResult> GetResivedInvitation()
        {
            //var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            //if (!Guid.TryParse(userIdClaim, out var userId)) return Unauthorized();

            var emailClaim = User.FindFirst(ClaimTypes.Email)?.Value;
            var invitations = await _context.Invitations
                .Where(i => i.Email == emailClaim && i.Status == "pending" && i.ExpiresAt > DateTime.UtcNow)
                .Include(i => i.Project)
                .Include(i => i.Inviter)
                .Select(i => new {
                    i.Token,
                    ProjectName = i.Project.Name,
                    InviterName = i.Inviter.Name,
                    SentAt = i.CreatedAt
                })
                .ToListAsync();

                return Ok(invitations);

        }
        // POST: api/invitation/respond
        [HttpPost("respond")]
        public async Task<IActionResult> RespondIvitation(string token, bool accept)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdClaim, out var userId)) return Unauthorized();

            var emailClaim = User.FindFirst(ClaimTypes.Email)?.Value;

            var invitation = await _context.Invitations
                .FirstOrDefaultAsync(i => i.Token == token && i.Status == "pending" && i.Email == emailClaim );

            if (invitation == null) return NotFound("Invitation not found or already responded");

            if (accept)
            {
                //add to project members
                _context.ProjectMembers.Add(new ProjectMember
                {
                    ProjectId = invitation.ProjectId,
                    UserId = userId,
                    Role = "member"
                });
                invitation.Status = "accepted";
            }
            else
            {
                invitation.Status = "declined";
            }
            await _context.SaveChangesAsync();

            return Ok();
        }
    }
}
