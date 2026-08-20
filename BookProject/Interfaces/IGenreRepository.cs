using BookProject.Models;

namespace BookProject.Interfaces
{
    public interface IGenreRepository
    {
        Task<List<Genre>> GetAllGenresAsync();
    }
}
