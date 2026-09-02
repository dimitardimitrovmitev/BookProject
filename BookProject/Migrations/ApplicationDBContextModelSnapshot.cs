using System;
using BookProject.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

#nullable disable

namespace BookProject.Migrations
{
    [DbContext(typeof(ApplicationDBContext))]
    partial class ApplicationDBContextModelSnapshot : ModelSnapshot
    {
        protected override void BuildModel(ModelBuilder modelBuilder)
        {
#pragma warning disable 612, 618
            modelBuilder
                .HasAnnotation("ProductVersion", "9.0.8")
                .HasAnnotation("Relational:MaxIdentifierLength", 128);

            SqlServerModelBuilderExtensions.UseIdentityColumns(modelBuilder);

            modelBuilder.Entity("BookProject.Models.Book", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("Author")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("CoverUrl")
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("Description")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("OpenLibraryId")
                        .HasColumnType("nvarchar(max)");

                    b.Property<DateTime>("PublishedDate")
                        .HasColumnType("datetime2");

                    b.Property<string>("Title")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.HasKey("Id");

                    b.ToTable("Books");
                });

            modelBuilder.Entity("BookProject.Models.BookGenre", b =>
                {
                    b.Property<int>("BookId")
                        .HasColumnType("int");

                    b.Property<int>("GenreId")
                        .HasColumnType("int");

                    b.HasKey("BookId", "GenreId");

                    b.HasIndex("GenreId");

                    b.ToTable("BookGenres");
                });

            modelBuilder.Entity("BookProject.Models.BookReview", b =>
                {
                    b.Property<int>("BookReviewId")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("BookReviewId"));

                    b.Property<int>("BookId")
                        .HasColumnType("int");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<int>("Rating")
                        .HasColumnType("int");

                    b.Property<string>("ReviewText")
                        .HasColumnType("nvarchar(max)");

                    b.Property<int>("UserId")
                        .HasColumnType("int");

                    b.HasKey("BookReviewId");

                    b.HasIndex("BookId");

                    b.HasIndex("UserId", "BookId")
                        .IsUnique();

                    b.ToTable("BookReviews");
                });

            modelBuilder.Entity("BookProject.Models.Character", b =>
                {
                    b.Property<int>("CharacterId")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("CharacterId"));

                    b.Property<int>("BookId")
                        .HasColumnType("int");

                    b.Property<string>("Description")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<bool>("Verified")
                        .HasColumnType("bit");

                    b.HasKey("CharacterId");

                    b.HasIndex("BookId");

                    b.ToTable("Characters");
                });

            modelBuilder.Entity("BookProject.Models.CharacterPortrait", b =>
                {
                    b.Property<int>("CharacterPortraitId")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("CharacterPortraitId"));

                    b.Property<string>("AppearanceDescription")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<int>("CharacterId")
                        .HasColumnType("int");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("ImageUrl")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("Prompt")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<long?>("Seed")
                        .HasColumnType("bigint");

                    b.Property<int>("UserId")
                        .HasColumnType("int");

                    b.HasKey("CharacterPortraitId");

                    b.HasIndex("CharacterId");

                    b.HasIndex("UserId", "CharacterId")
                        .IsUnique();

                    b.ToTable("CharacterPortraits");
                });

            modelBuilder.Entity("BookProject.Models.CharacterReview", b =>
                {
                    b.Property<int>("CharacterReviewId")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("CharacterReviewId"));

                    b.Property<string>("AiImageUrl")
                        .HasColumnType("nvarchar(max)");

                    b.Property<float>("CharacterDevelopment")
                        .HasColumnType("real");

                    b.Property<int>("CharacterId")
                        .HasColumnType("int");

                    b.Property<float>("ConsistencyBelievability")
                        .HasColumnType("real");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<float>("DepthComplexity")
                        .HasColumnType("real");

                    b.Property<float>("ImpactOnStory")
                        .HasColumnType("real");

                    b.Property<float>("Memorability")
                        .HasColumnType("real");

                    b.Property<float>("OverallRating")
                        .HasColumnType("real");

                    b.Property<string>("ReviewText")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<int>("UserId")
                        .HasColumnType("int");

                    b.HasKey("CharacterReviewId");

                    b.HasIndex("CharacterId");

                    b.HasIndex("UserId", "CharacterId")
                        .IsUnique();

                    b.ToTable("CharacterReviews");
                });

            modelBuilder.Entity("BookProject.Models.Genre", b =>
                {
                    b.Property<int>("GenreId")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("GenreId"));

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.HasKey("GenreId");

                    b.HasIndex("Name")
                        .IsUnique();

                    b.ToTable("Genres");

                    b.HasData(
                        new
                        {
                            GenreId = 1,
                            Name = "Fantasy"
                        },
                        new
                        {
                            GenreId = 2,
                            Name = "Science Fiction"
                        },
                        new
                        {
                            GenreId = 3,
                            Name = "Dystopian"
                        },
                        new
                        {
                            GenreId = 4,
                            Name = "Adventure"
                        },
                        new
                        {
                            GenreId = 5,
                            Name = "Mystery"
                        },
                        new
                        {
                            GenreId = 6,
                            Name = "Thriller"
                        },
                        new
                        {
                            GenreId = 7,
                            Name = "Horror"
                        },
                        new
                        {
                            GenreId = 8,
                            Name = "Romance"
                        },
                        new
                        {
                            GenreId = 9,
                            Name = "Historical Fiction"
                        },
                        new
                        {
                            GenreId = 10,
                            Name = "Literary Fiction"
                        },
                        new
                        {
                            GenreId = 11,
                            Name = "Contemporary"
                        },
                        new
                        {
                            GenreId = 12,
                            Name = "Young Adult"
                        },
                        new
                        {
                            GenreId = 13,
                            Name = "Children's"
                        },
                        new
                        {
                            GenreId = 14,
                            Name = "Classics"
                        },
                        new
                        {
                            GenreId = 15,
                            Name = "Crime"
                        },
                        new
                        {
                            GenreId = 16,
                            Name = "Paranormal"
                        },
                        new
                        {
                            GenreId = 17,
                            Name = "Magical Realism"
                        },
                        new
                        {
                            GenreId = 18,
                            Name = "Graphic Novel"
                        },
                        new
                        {
                            GenreId = 19,
                            Name = "Short Stories"
                        },
                        new
                        {
                            GenreId = 20,
                            Name = "Poetry"
                        },
                        new
                        {
                            GenreId = 21,
                            Name = "Biography"
                        },
                        new
                        {
                            GenreId = 22,
                            Name = "Memoir"
                        },
                        new
                        {
                            GenreId = 23,
                            Name = "History"
                        },
                        new
                        {
                            GenreId = 24,
                            Name = "Philosophy"
                        },
                        new
                        {
                            GenreId = 25,
                            Name = "Psychology"
                        },
                        new
                        {
                            GenreId = 26,
                            Name = "Self-Help"
                        },
                        new
                        {
                            GenreId = 27,
                            Name = "Science"
                        },
                        new
                        {
                            GenreId = 28,
                            Name = "Business"
                        },
                        new
                        {
                            GenreId = 29,
                            Name = "Travel"
                        },
                        new
                        {
                            GenreId = 30,
                            Name = "True Crime"
                        },
                        new
                        {
                            GenreId = 31,
                            Name = "Drama"
                        },
                        new
                        {
                            GenreId = 32,
                            Name = "Western"
                        });
                });

            modelBuilder.Entity("BookProject.Models.ImageGeneration", b =>
                {
                    b.Property<int>("ImageGenerationId")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("ImageGenerationId"));

                    b.Property<DateTime>("GeneratedAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("ImageUrl")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("Prompt")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<int>("SceneId")
                        .HasColumnType("int");

                    b.Property<int>("UserId")
                        .HasColumnType("int");

                    b.HasKey("ImageGenerationId");

                    b.HasIndex("SceneId");

                    b.HasIndex("UserId");

                    b.ToTable("ImageGenerations");
                });

            modelBuilder.Entity("BookProject.Models.ImageGenerationCharacter", b =>
                {
                    b.Property<int>("ImageGenerationId")
                        .HasColumnType("int");

                    b.Property<int>("CharacterId")
                        .HasColumnType("int");

                    b.HasKey("ImageGenerationId", "CharacterId");

                    b.HasIndex("CharacterId");

                    b.ToTable("ImageGenerationCharacters");
                });

            modelBuilder.Entity("BookProject.Models.Report", b =>
                {
                    b.Property<int>("ReportId")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("ReportId"));

                    b.Property<int>("EntityId")
                        .HasColumnType("int");

                    b.Property<string>("EntityType")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("Reason")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<DateTime>("ReportedAt")
                        .HasColumnType("datetime2");

                    b.Property<bool>("Resolved")
                        .HasColumnType("bit");

                    b.Property<int>("UserId")
                        .HasColumnType("int");

                    b.HasKey("ReportId");

                    b.HasIndex("UserId");

                    b.ToTable("Reports");
                });

            modelBuilder.Entity("BookProject.Models.Scene", b =>
                {
                    b.Property<int>("SceneId")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("SceneId"));

                    b.Property<int?>("BookId")
                        .HasColumnType("int");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("Title")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<int>("UserId")
                        .HasColumnType("int");

                    b.HasKey("SceneId");

                    b.HasIndex("BookId");

                    b.HasIndex("UserId");

                    b.ToTable("Scenes");
                });

            modelBuilder.Entity("BookProject.Models.SceneCharacter", b =>
                {
                    b.Property<int>("SceneId")
                        .HasColumnType("int");

                    b.Property<int>("CharacterId")
                        .HasColumnType("int");

                    b.HasKey("SceneId", "CharacterId");

                    b.HasIndex("CharacterId");

                    b.ToTable("SceneCharacters");
                });

            modelBuilder.Entity("BookProject.Models.User", b =>
                {
                    b.Property<int>("UserId")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("UserId"));

                    b.Property<string>("Email")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("PasswordHash")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("Role")
                        .IsRequired()
                        .ValueGeneratedOnAdd()
                        .HasColumnType("nvarchar(max)")
                        .HasDefaultValue("User");

                    b.Property<string>("Username")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.HasKey("UserId");

                    b.ToTable("Users");
                });

            modelBuilder.Entity("BookProject.Models.UserBook", b =>
                {
                    b.Property<int>("UserId")
                        .HasColumnType("int");

                    b.Property<int>("BookId")
                        .HasColumnType("int");

                    b.Property<DateTime?>("ReadDate")
                        .HasColumnType("datetime2");

                    b.Property<int>("Status")
                        .HasColumnType("int");

                    b.HasKey("UserId", "BookId");

                    b.HasIndex("BookId");

                    b.ToTable("UserBooks");
                });

            modelBuilder.Entity("BookProject.Models.BookGenre", b =>
                {
                    b.HasOne("BookProject.Models.Book", "Book")
                        .WithMany("BookGenres")
                        .HasForeignKey("BookId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.HasOne("BookProject.Models.Genre", "Genre")
                        .WithMany("BookGenres")
                        .HasForeignKey("GenreId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Book");

                    b.Navigation("Genre");
                });

            modelBuilder.Entity("BookProject.Models.BookReview", b =>
                {
                    b.HasOne("BookProject.Models.Book", "Book")
                        .WithMany("Reviews")
                        .HasForeignKey("BookId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.HasOne("BookProject.Models.User", "User")
                        .WithMany("BookReviews")
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Book");

                    b.Navigation("User");
                });

            modelBuilder.Entity("BookProject.Models.Character", b =>
                {
                    b.HasOne("BookProject.Models.Book", "Book")
                        .WithMany("Characters")
                        .HasForeignKey("BookId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Book");
                });

            modelBuilder.Entity("BookProject.Models.CharacterPortrait", b =>
                {
                    b.HasOne("BookProject.Models.Character", "Character")
                        .WithMany()
                        .HasForeignKey("CharacterId")
                        .OnDelete(DeleteBehavior.NoAction)
                        .IsRequired();

                    b.HasOne("BookProject.Models.User", "User")
                        .WithMany()
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Character");

                    b.Navigation("User");
                });

            modelBuilder.Entity("BookProject.Models.CharacterReview", b =>
                {
                    b.HasOne("BookProject.Models.Character", "Character")
                        .WithMany("Reviews")
                        .HasForeignKey("CharacterId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.HasOne("BookProject.Models.User", "User")
                        .WithMany("CharacterReviews")
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Character");

                    b.Navigation("User");
                });

            modelBuilder.Entity("BookProject.Models.ImageGeneration", b =>
                {
                    b.HasOne("BookProject.Models.Scene", "Scene")
                        .WithMany("Generations")
                        .HasForeignKey("SceneId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.HasOne("BookProject.Models.User", "User")
                        .WithMany("Generations")
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.NoAction)
                        .IsRequired();

                    b.Navigation("Scene");

                    b.Navigation("User");
                });

            modelBuilder.Entity("BookProject.Models.ImageGenerationCharacter", b =>
                {
                    b.HasOne("BookProject.Models.Character", "Character")
                        .WithMany("ImageGenerationCharacters")
                        .HasForeignKey("CharacterId")
                        .OnDelete(DeleteBehavior.NoAction)
                        .IsRequired();

                    b.HasOne("BookProject.Models.ImageGeneration", "ImageGeneration")
                        .WithMany("ImageGenerationCharacters")
                        .HasForeignKey("ImageGenerationId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Character");

                    b.Navigation("ImageGeneration");
                });

            modelBuilder.Entity("BookProject.Models.Report", b =>
                {
                    b.HasOne("BookProject.Models.User", "User")
                        .WithMany("Reports")
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("User");
                });

            modelBuilder.Entity("BookProject.Models.Scene", b =>
                {
                    b.HasOne("BookProject.Models.Book", null)
                        .WithMany("Scenes")
                        .HasForeignKey("BookId");

                    b.HasOne("BookProject.Models.User", "User")
                        .WithMany("Scenes")
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("User");
                });

            modelBuilder.Entity("BookProject.Models.SceneCharacter", b =>
                {
                    b.HasOne("BookProject.Models.Character", "Character")
                        .WithMany("SceneCharacters")
                        .HasForeignKey("CharacterId")
                        .OnDelete(DeleteBehavior.NoAction)
                        .IsRequired();

                    b.HasOne("BookProject.Models.Scene", "Scene")
                        .WithMany("SceneCharacters")
                        .HasForeignKey("SceneId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Character");

                    b.Navigation("Scene");
                });

            modelBuilder.Entity("BookProject.Models.UserBook", b =>
                {
                    b.HasOne("BookProject.Models.Book", "Book")
                        .WithMany()
                        .HasForeignKey("BookId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.HasOne("BookProject.Models.User", "User")
                        .WithMany("UserBooks")
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Book");

                    b.Navigation("User");
                });

            modelBuilder.Entity("BookProject.Models.Book", b =>
                {
                    b.Navigation("BookGenres");

                    b.Navigation("Characters");

                    b.Navigation("Reviews");

                    b.Navigation("Scenes");
                });

            modelBuilder.Entity("BookProject.Models.Character", b =>
                {
                    b.Navigation("ImageGenerationCharacters");

                    b.Navigation("Reviews");

                    b.Navigation("SceneCharacters");
                });

            modelBuilder.Entity("BookProject.Models.Genre", b =>
                {
                    b.Navigation("BookGenres");
                });

            modelBuilder.Entity("BookProject.Models.ImageGeneration", b =>
                {
                    b.Navigation("ImageGenerationCharacters");
                });

            modelBuilder.Entity("BookProject.Models.Scene", b =>
                {
                    b.Navigation("Generations");

                    b.Navigation("SceneCharacters");
                });

            modelBuilder.Entity("BookProject.Models.User", b =>
                {
                    b.Navigation("BookReviews");

                    b.Navigation("CharacterReviews");

                    b.Navigation("Generations");

                    b.Navigation("Reports");

                    b.Navigation("Scenes");

                    b.Navigation("UserBooks");
                });
#pragma warning restore 612, 618
        }
    }
}
