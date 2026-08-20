using System.ComponentModel.DataAnnotations;

namespace BookProject.Models
{
    // A book genre (e.g. "Fantasy", "Mystery"). Seeded with a fixed starter set
    // via HasData; books are linked through the BookGenre join table.
    public class Genre
    {
        public int GenreId { get; set; }

        // Bounded length so the Name column can carry a UNIQUE index
        // (SQL Server can't index nvarchar(max)).
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = null!;

        public ICollection<BookGenre> BookGenres { get; set; } = new List<BookGenre>();
    }
}
