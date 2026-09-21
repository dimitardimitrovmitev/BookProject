using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BookProject.Models
{
    public class CharacterReview
    {
        public int CharacterReviewId { get; set; }
        public int CharacterId { get; set; }
        public int UserId { get; set; }
        [MaxLength(3000)]
        public string ReviewText { get; set; } = null!;

        public float DepthComplexity { get; set; }
        public float CharacterDevelopment { get; set; }
        public float ConsistencyBelievability { get; set; }
        public float ImpactOnStory { get; set; }
        public float Memorability { get; set; }

        public float OverallRating { get; set; }
        [MaxLength(500)]
        public string? AiImageUrl { get; set; }

        
        [NotMapped]
        public string? PortraitImageUrl { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Character Character { get; set; } = null!;
        public User User { get; set; } = null!;
    }
}