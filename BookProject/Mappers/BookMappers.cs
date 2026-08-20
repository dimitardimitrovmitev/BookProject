using BookProject.DTOs;
using BookProject.Models;
using static BookProject.DTOs.BookDTOs;


namespace BookProject.Mappers
{
    public static class BookMappers
    {
        public static Book ToBookFromCreateDTO(this BookCreateDTO book)
        {
            return new Book
            {
                Title = book.Title,
                Author = book.Author,
                Description = book.Description,
                PublishedDate = book.PublishedDate,
                OpenLibraryId = book.OpenLibraryId,
                CoverUrl = book.CoverUrl,
                BookGenres = (book.GenreIds ?? new List<int>())
                    .Distinct()
                    .Select(genreId => new BookGenre { GenreId = genreId })
                    .ToList()
            };
        }

        public static BookReadDTO ToReadDTO(this Book book)
        {
            return new BookReadDTO
            {
                Id = book.Id,
                Title = book.Title,
                Author = book.Author,
                Description = book.Description,
                PublishedDate = book.PublishedDate,
                OpenLibraryId = book.OpenLibraryId,
                CoverUrl = book.CoverUrl,
                ReviewCount = book.Reviews.Count,
                AverageRating = book.Reviews.Count > 0
                    ? (float)book.Reviews.Average(r => r.Rating)
                    : null,
                Genres = book.BookGenres
                    .Where(bg => bg.Genre != null)
                    .Select(bg => bg.Genre.ToReadDTO())
                    .OrderBy(g => g.Name)
                    .ToList()
            };
        }

        public static BookOpenLibraryDTO ToOpenLibraryDTO(this Book book)
        {
            return new BookOpenLibraryDTO
            {
                openlibraryId = book.OpenLibraryId
            };
        }
    }
}