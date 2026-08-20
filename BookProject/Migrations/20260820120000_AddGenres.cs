using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace BookProject.Migrations
{
    /// <inheritdoc />
    public partial class AddGenres : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Genres",
                columns: table => new
                {
                    GenreId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Genres", x => x.GenreId);
                });

            migrationBuilder.CreateTable(
                name: "BookGenres",
                columns: table => new
                {
                    BookId = table.Column<int>(type: "int", nullable: false),
                    GenreId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookGenres", x => new { x.BookId, x.GenreId });
                    table.ForeignKey(
                        name: "FK_BookGenres_Books_BookId",
                        column: x => x.BookId,
                        principalTable: "Books",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BookGenres_Genres_GenreId",
                        column: x => x.GenreId,
                        principalTable: "Genres",
                        principalColumn: "GenreId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Genres",
                columns: new[] { "GenreId", "Name" },
                values: new object[,]
                {
                    { 1, "Fantasy" },
                    { 2, "Science Fiction" },
                    { 3, "Dystopian" },
                    { 4, "Adventure" },
                    { 5, "Mystery" },
                    { 6, "Thriller" },
                    { 7, "Horror" },
                    { 8, "Romance" },
                    { 9, "Historical Fiction" },
                    { 10, "Literary Fiction" },
                    { 11, "Contemporary" },
                    { 12, "Young Adult" },
                    { 13, "Children's" },
                    { 14, "Classics" },
                    { 15, "Crime" },
                    { 16, "Paranormal" },
                    { 17, "Magical Realism" },
                    { 18, "Graphic Novel" },
                    { 19, "Short Stories" },
                    { 20, "Poetry" },
                    { 21, "Biography" },
                    { 22, "Memoir" },
                    { 23, "History" },
                    { 24, "Philosophy" },
                    { 25, "Psychology" },
                    { 26, "Self-Help" },
                    { 27, "Science" },
                    { 28, "Business" },
                    { 29, "Travel" },
                    { 30, "True Crime" },
                    { 31, "Drama" },
                    { 32, "Western" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_BookGenres_GenreId",
                table: "BookGenres",
                column: "GenreId");

            migrationBuilder.CreateIndex(
                name: "IX_Genres_Name",
                table: "Genres",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BookGenres");

            migrationBuilder.DropTable(
                name: "Genres");
        }
    }
}
