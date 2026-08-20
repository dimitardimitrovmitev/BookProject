using BookProject.Models;
using static BookProject.DTOs.GenreDTOs;

namespace BookProject.Mappers
{
    public static class GenreMappers
    {
        public static GenreReadDTO ToReadDTO(this Genre genre)
        {
            return new GenreReadDTO
            {
                GenreId = genre.GenreId,
                Name = genre.Name
            };
        }
    }
}
