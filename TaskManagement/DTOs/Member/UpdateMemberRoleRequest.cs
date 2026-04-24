namespace TaskManagement.DTOs.Member
{
    public class UpdateMemberRoleRequest
    {
        public Guid ProjectId { get; set; }
        public Guid UserId { get; set; }
        public string Role { get; set; }
    }
}
