namespace TaskManagement.DTOs.Invitation
{
    public class SendInvitationRequest
    {
        public Guid ProjectId { get; set; }
        public string Email { get; set; }
    }
}
