namespace TaskManagement.DTOs.Task
{
    public class CreateTaskRequest
    {
        public Guid ProjectId { get; set; }
        public string Title { get; set; }
        public string? Description { get; set; }
        public string? Priority { get; set; }
        public Guid? AssigneeId { get; set; } 
        public DateTime? DueDate { get; set; }
    }
}
