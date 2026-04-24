using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TaskManagement.Models
{
    [Table("project_members")]
    public class ProjectMember
    {
        [Column("project_id")]
        public Guid ProjectId { get; set; }

        [Column("user_id")]
        public Guid UserId { get; set; }

        [Column("role")]
        [Required]
        public string Role { get; set; } = "member";

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        //Navigation properties
        [ForeignKey("ProjectId")]
        public virtual Project Project { get; set; }

        [ForeignKey("UserId")]
        public virtual User User { get; set; }
    }
}
