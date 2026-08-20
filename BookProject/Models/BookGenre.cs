namespace BookProject.Models
{
    // Join entity for the Book <-> Genre many-to-many relationship.
    // Composite key { BookId, GenreId } configured in ApplicationDBContext.
    public class BookGenre
    {
        public int BookId { get; set; }
        public int GenreId { get; set; }

        public Book Book { get; set; } = null!;
        public Genre Genre { get; set; } = null!;
    }
}
