using System.ComponentModel.DataAnnotations;
namespace BookProject.Models
{
    public class Report
    {
        public int ReportId { get; set; }
        public int UserId { get; set; }
        [MaxLength(200)]
        public string EntityType { get; set; } = null!;
        public int EntityId { get; set; }
        [MaxLength(2000)]
        public string Reason { get; set; } = null!;
        public DateTime ReportedAt { get; set; } = DateTime.UtcNow;
        public bool Resolved { get; set; } = false;

        public User User { get; set; } = null!;
    }
}
