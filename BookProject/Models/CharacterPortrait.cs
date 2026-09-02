namespace BookProject.Models
{
  
    public class CharacterPortrait
    {
        public int CharacterPortraitId { get; set; }

        public int UserId { get; set; }
        public int CharacterId { get; set; }

        public string ImageUrl { get; set; } = null!;

        public string Prompt { get; set; } = null!;

        public string AppearanceDescription { get; set; } = null!;

        public long? Seed { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public User User { get; set; } = null!;
        public Character Character { get; set; } = null!;
    }
}
