using System.ComponentModel.DataAnnotations;

namespace BookProject.Models
{

    public class Genre
    {
        public int GenreId { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = null!;

        public ICollection<BookGenre> BookGenres { get; set; } = new List<BookGenre>();
    }
}
