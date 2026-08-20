using BookProject.Interfaces;
using BookProject.Mappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookProject.Controllers
{
    [Authorize]
    [Route("genre")]
    [ApiController]
    public class GenreController : ControllerBase
    {
        private readonly IGenreRepository _genreRepo;

        public GenreController(IGenreRepository genreRepo)
        {
            _genreRepo = genreRepo;
        }

        // The full list of genres — used to populate the filter and the
        // genre picker in the book form.
        [HttpGet]
        public async Task<IActionResult> GetGenres()
        {
            var genres = await _genreRepo.GetAllGenresAsync();
            return Ok(genres.Select(g => g.ToReadDTO()));
        }
    }
}
