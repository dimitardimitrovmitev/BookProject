using BookProject.Models;
using Microsoft.EntityFrameworkCore;

namespace BookProject.Data
{
    public class ApplicationDBContext : DbContext
    {
        public ApplicationDBContext(DbContextOptions<ApplicationDBContext> options)
            : base(options) { }

        public DbSet<User> Users { get; set; } = null!;
        public DbSet<Book> Books { get; set; } = null!;
        public DbSet<Character> Characters { get; set; } = null!;
        public DbSet<Scene> Scenes { get; set; } = null!;
        public DbSet<SceneCharacter> SceneCharacters { get; set; } = null!;
        public DbSet<UserBook> UserBooks { get; set; } = null!;
        public DbSet<BookReview> BookReviews { get; set; } = null!;
        public DbSet<CharacterReview> CharacterReviews { get; set; } = null!;
        public DbSet<ImageGeneration> ImageGenerations { get; set; } = null!;
        public DbSet<Report> Reports { get; set; } = null!;
        public DbSet<ImageGenerationCharacter> ImageGenerationCharacters { get; set; } = null!;
        public DbSet<CharacterPortrait> CharacterPortraits { get; set; } = null!;
        public DbSet<Genre> Genres { get; set; } = null!;
        public DbSet<BookGenre> BookGenres { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // USER - default role
            modelBuilder.Entity<User>()
                .Property(u => u.Role)
                .HasDefaultValue("User");

            // USER → SCENE
            modelBuilder.Entity<Scene>()
                .HasOne(s => s.User)
                .WithMany(u => u.Scenes)
                .HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // USER → IMAGE GENERATION
            modelBuilder.Entity<ImageGeneration>()
                .HasOne(ig => ig.User)
                .WithMany(u => u.Generations)
                .HasForeignKey(ig => ig.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            // SCENE → IMAGE GENERATION
            modelBuilder.Entity<ImageGeneration>()
                .HasOne(ig => ig.Scene)
                .WithMany(s => s.Generations)
                .HasForeignKey(ig => ig.SceneId)
                .OnDelete(DeleteBehavior.Cascade);

            // BOOK → CHARACTER (one-to-many)
            modelBuilder.Entity<Character>()
                .HasOne(c => c.Book)
                .WithMany(b => b.Characters)
                .HasForeignKey(c => c.BookId)
                .OnDelete(DeleteBehavior.Cascade);

            // SCENECHARACTER many-to-many
            modelBuilder.Entity<SceneCharacter>()
                .HasKey(sc => new { sc.SceneId, sc.CharacterId });

            modelBuilder.Entity<SceneCharacter>()
                .HasOne(sc => sc.Scene)
                .WithMany(s => s.SceneCharacters)
                .HasForeignKey(sc => sc.SceneId);

            modelBuilder.Entity<SceneCharacter>()
                .HasOne(sc => sc.Character)
                .WithMany(c => c.SceneCharacters)
                .HasForeignKey(sc => sc.CharacterId)
                .OnDelete(DeleteBehavior.NoAction);

            // USERBOOK (many-to-many join with composite key)
            modelBuilder.Entity<UserBook>()
                .HasKey(ub => new { ub.UserId, ub.BookId });

            modelBuilder.Entity<UserBook>()
                .HasOne(ub => ub.User)
                .WithMany(u => u.UserBooks)
                .HasForeignKey(ub => ub.UserId);

            modelBuilder.Entity<UserBook>()
                .HasOne(ub => ub.Book)
                .WithMany()
                .HasForeignKey(ub => ub.BookId);

            // BOOKREVIEW (one per user per book)
            modelBuilder.Entity<BookReview>()
                .HasIndex(br => new { br.UserId, br.BookId })
                .IsUnique();

            // CHARACTERREVIEW (one per user per character)
            modelBuilder.Entity<CharacterReview>()
                .HasIndex(cr => new { cr.UserId, cr.CharacterId })
                .IsUnique();

            modelBuilder.Entity<ImageGenerationCharacter>()
                .HasKey(igc => new { igc.ImageGenerationId, igc.CharacterId });

            modelBuilder.Entity<ImageGenerationCharacter>()
                .HasOne(igc => igc.ImageGeneration)
                .WithMany(ig => ig.ImageGenerationCharacters)
                .HasForeignKey(igc => igc.ImageGenerationId);

            modelBuilder.Entity<ImageGenerationCharacter>()
                .HasOne(igc => igc.Character)
                .WithMany(c => c.ImageGenerationCharacters)
                .HasForeignKey(igc => igc.CharacterId)
                .OnDelete(DeleteBehavior.NoAction);

            // CHARACTER PORTRAIT — one current portrait per user per character.
            modelBuilder.Entity<CharacterPortrait>()
                .HasIndex(cp => new { cp.UserId, cp.CharacterId })
                .IsUnique();

            modelBuilder.Entity<CharacterPortrait>()
                .HasOne(cp => cp.User)
                .WithMany()
                .HasForeignKey(cp => cp.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // NoAction here (cleaned up in application code on character delete)
            // to avoid SQL Server's multiple-cascade-path restriction.
            modelBuilder.Entity<CharacterPortrait>()
                .HasOne(cp => cp.Character)
                .WithMany()
                .HasForeignKey(cp => cp.CharacterId)
                .OnDelete(DeleteBehavior.NoAction);

            // GENRE — unique name so the same genre can't be seeded/added twice.
            modelBuilder.Entity<Genre>()
                .HasIndex(g => g.Name)
                .IsUnique();

            // BOOKGENRE (many-to-many join with composite key)
            modelBuilder.Entity<BookGenre>()
                .HasKey(bg => new { bg.BookId, bg.GenreId });

            modelBuilder.Entity<BookGenre>()
                .HasOne(bg => bg.Book)
                .WithMany(b => b.BookGenres)
                .HasForeignKey(bg => bg.BookId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<BookGenre>()
                .HasOne(bg => bg.Genre)
                .WithMany(g => g.BookGenres)
                .HasForeignKey(bg => bg.GenreId)
                .OnDelete(DeleteBehavior.Cascade);

            // Seed a fixed starter set of genres. IDs are stable so data/SQL can
            // reference them directly.
            modelBuilder.Entity<Genre>().HasData(
                new Genre { GenreId = 1, Name = "Fantasy" },
                new Genre { GenreId = 2, Name = "Science Fiction" },
                new Genre { GenreId = 3, Name = "Dystopian" },
                new Genre { GenreId = 4, Name = "Adventure" },
                new Genre { GenreId = 5, Name = "Mystery" },
                new Genre { GenreId = 6, Name = "Thriller" },
                new Genre { GenreId = 7, Name = "Horror" },
                new Genre { GenreId = 8, Name = "Romance" },
                new Genre { GenreId = 9, Name = "Historical Fiction" },
                new Genre { GenreId = 10, Name = "Literary Fiction" },
                new Genre { GenreId = 11, Name = "Contemporary" },
                new Genre { GenreId = 12, Name = "Young Adult" },
                new Genre { GenreId = 13, Name = "Children's" },
                new Genre { GenreId = 14, Name = "Classics" },
                new Genre { GenreId = 15, Name = "Crime" },
                new Genre { GenreId = 16, Name = "Paranormal" },
                new Genre { GenreId = 17, Name = "Magical Realism" },
                new Genre { GenreId = 18, Name = "Graphic Novel" },
                new Genre { GenreId = 19, Name = "Short Stories" },
                new Genre { GenreId = 20, Name = "Poetry" },
                new Genre { GenreId = 21, Name = "Biography" },
                new Genre { GenreId = 22, Name = "Memoir" },
                new Genre { GenreId = 23, Name = "History" },
                new Genre { GenreId = 24, Name = "Philosophy" },
                new Genre { GenreId = 25, Name = "Psychology" },
                new Genre { GenreId = 26, Name = "Self-Help" },
                new Genre { GenreId = 27, Name = "Science" },
                new Genre { GenreId = 28, Name = "Business" },
                new Genre { GenreId = 29, Name = "Travel" },
                new Genre { GenreId = 30, Name = "True Crime" },
                new Genre { GenreId = 31, Name = "Drama" },
                new Genre { GenreId = 32, Name = "Western" }
            );
        }
    }
}