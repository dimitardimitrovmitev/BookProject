using System.ComponentModel.DataAnnotations;

namespace BookProject.Models
{
    public class Book
    {
        public int Id { get; set; }

        [MaxLength(300)]
        public string Title { get; set; } = null!;
        
        [MaxLength(200)]
        public string Author { get; set; } = null!;

        [MaxLength(2000)]
        public string Description { get; set; } = null!;

        public DateTime PublishedDate { get; set; } = DateTime.Now;
        [MaxLength(200)]
        public string? OpenLibraryId { get; set; } = null!;
        [MaxLength(500)]
        public string? CoverUrl { get; set; }


        public ICollection<Character> Characters { get; set; } = new List<Character>();

        public ICollection<Scene> Scenes { get; set; } = new List<Scene>();

        public ICollection<BookReview> Reviews { get; set; } = new List<BookReview>();

        public ICollection<BookGenre> BookGenres { get; set; } = new List<BookGenre>();

    }
}
