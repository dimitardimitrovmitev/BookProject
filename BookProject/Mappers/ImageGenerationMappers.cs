using BookProject.Models;
using static BookProject.DTOs.ImageGenerationDTOs;

namespace BookProject.Mappers
{
    public static class ImageGenerationMappers
    {
        public static ImageGenerationReadDTO ToReadDTO(this ImageGeneration g)
        {
            return new ImageGenerationReadDTO
            {
                ImageGenerationId = g.ImageGenerationId,
                UserId = g.UserId,
                SceneId = g.SceneId,
                SceneTitle = g.Scene?.Title,
                ImageUrl = g.ImageUrl,
                Prompt = g.Prompt,
                GeneratedAt = g.GeneratedAt,
                Characters = (g.ImageGenerationCharacters ?? new List<ImageGenerationCharacter>())
                    .Where(igc => igc.Character != null)
                    .Select(igc => new ImageGenerationCharacterDTO
                    {
                        CharacterId = igc.CharacterId,
                        Name = igc.Character.Name,
                        BookTitle = igc.Character.Book?.Title
                    })
                    .ToList()
            };
        }
    }
}
