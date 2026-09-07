using System.ComponentModel.DataAnnotations.Schema;

namespace BookProject.Models
{
    public class CharacterReview
    {
        public int CharacterReviewId { get; set; }
        public int CharacterId { get; set; }
        public int UserId { get; set; }

        public string ReviewText { get; set; } = null!;

        public float DepthComplexity { get; set; }
        public float CharacterDevelopment { get; set; }
        public float ConsistencyBelievability { get; set; }
        public float ImpactOnStory { get; set; }
        public float Memorability { get; set; }

        public float OverallRating { get; set; }

        public string? AiImageUrl { get; set; }

        /// <summary>
        /// The portrait the review's author generated for this character.
        /// Not stored on the review - resolved at read time from CharacterPortraits.
        /// </summary>
        [NotMapped]
        public string? PortraitImageUrl { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Character Character { get; set; } = null!;
        public User User { get; set; } = null!;
    }
}