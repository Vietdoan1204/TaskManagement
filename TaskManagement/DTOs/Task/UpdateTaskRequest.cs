namespace TaskManagement.DTOs.Task
{
    public class UpdateTaskRequest
    {
        public string? Title { get; set; }
        public string? Description { get; set; }
        public string? Status { get; set; }
        public Guid? AssigneeId { get; set; }
        public DateTime? DueDate { get; set; }
    }
}
