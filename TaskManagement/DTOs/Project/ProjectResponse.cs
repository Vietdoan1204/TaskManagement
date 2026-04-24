namespace TaskManagement.DTOs.Project
{
    public class ProjectResponse
    {
        public Guid Id { get; set; }

        public string Name { get; set; }

        public string? Description { get; set; }

        public Guid OwnerId { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
