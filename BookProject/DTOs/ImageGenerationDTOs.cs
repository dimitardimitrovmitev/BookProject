using System.ComponentModel.DataAnnotations;

namespace BookProject.DTOs
{
    public class ImageGenerationDTOs
    {
        public class ImageGenerationCharacterDTO
        {
            public int CharacterId { get; set; }
            public string? Name { get; set; }
            public string? BookTitle { get; set; }
        }

        public class ImageGenerationReadDTO
        {
            public int ImageGenerationId { get; set; }
            public int UserId { get; set; }
            public int SceneId { get; set; }
            public string? SceneTitle { get; set; }
            public string ImageUrl { get; set; } = null!;
            public string Prompt { get; set; } = null!;
            public DateTime GeneratedAt { get; set; }
            public List<ImageGenerationCharacterDTO> Characters { get; set; } = new();
        }

        public class GenerateRequestDto
        {
            [Range(1, int.MaxValue, ErrorMessage = "A valid SceneId is required.")]
            public int SceneId { get; set; }

            [Required]
            [StringLength(1000, MinimumLength = 2, ErrorMessage = "Prompt must be between 2 and 1000 characters.")]
            public string Prompt { get; set; } = null!;

            public List<int>? CharacterIds { get; set; }
        }

    
        public class GenerateSceneRequestDto
        {
            [StringLength(200, ErrorMessage = "Title must be at most 200 characters.")]
            public string? Title { get; set; }

            [Required]
            [StringLength(1000, MinimumLength = 2, ErrorMessage = "Prompt must be between 2 and 1000 characters.")]
            public string Prompt { get; set; } = null!;

            public int? CharacterId { get; set; }

           
            public bool EnhanceWithBookContext { get; set; } = false;
        }
    }
}
