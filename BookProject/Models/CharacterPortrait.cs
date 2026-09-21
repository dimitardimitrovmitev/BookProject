using System.ComponentModel.DataAnnotations;
namespace BookProject.Models
{
  
    public class CharacterPortrait
    {
        public int CharacterPortraitId { get; set; }

        public int UserId { get; set; }
        public int CharacterId { get; set; }
        [MaxLength(600)]
        public string ImageUrl { get; set; } = null!;
        [MaxLength(3000)]
        public string Prompt { get; set; } = null!;
        [MaxLength(2000)]
        public string AppearanceDescription { get; set; } = null!;
        
        public long? Seed { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public User User { get; set; } = null!;
        public Character Character { get; set; } = null!;
    }
}
