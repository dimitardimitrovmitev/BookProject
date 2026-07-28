namespace BookProject.Models
{
    // A user's personal AI-generated portrait for a character.
    // One current portrait per (UserId, CharacterId) — enforced by a unique index.
    // Independent of CharacterReview so a portrait can exist without a full review.
    public class CharacterPortrait
    {
        public int CharacterPortraitId { get; set; }

        public int UserId { get; set; }
        public int CharacterId { get; set; }

        // Relative URL of the generated image, e.g. "/generated/{guid}.png".
        public string ImageUrl { get; set; } = null!;

        // The full prompt sent to the image model (for reference/regeneration).
        public string Prompt { get; set; } = null!;

        // The appearance text used to build the portrait. Reused in scene prompts
        // so the character keeps a consistent look ("descriptive consistency").
        public string AppearanceDescription { get; set; } = null!;

        // The seed the image model used, so the look can be reproduced.
        public long? Seed { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public User User { get; set; } = null!;
        public Character Character { get; set; } = null!;
    }
}
