using System.ComponentModel.DataAnnotations;

namespace BookProject.DTOs
{
    public static class CharacterPortraitDTOs
    {
        // Request to generate (or regenerate) a portrait for a character.
        public class GeneratePortraitRequestDTO
        {
            [Range(1, int.MaxValue, ErrorMessage = "A valid CharacterId is required.")]
            public int CharacterId { get; set; }

            // Optional. If empty, the character's default Description is used.
            [StringLength(2000, ErrorMessage = "Appearance description must be at most 2000 characters.")]
            public string? AppearanceDescription { get; set; }
        }

        public class CharacterPortraitReadDTO
        {
            public int CharacterPortraitId { get; set; }
            public int UserId { get; set; }
            public int CharacterId { get; set; }
            public string? CharacterName { get; set; }
            public string? BookTitle { get; set; }
            public string ImageUrl { get; set; } = null!;
            public string AppearanceDescription { get; set; } = null!;
            public DateTime CreatedAt { get; set; }
        }
    }
}
