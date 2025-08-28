using BookRecommenderApi.Data;
using BookRecommenderApi.Models;
using Microsoft.EntityFrameworkCore;

namespace BookRecommenderApi.Services
{
    public interface IBookService
    {
        Task<List<Book>> GetBooks();
        Task<Book?> GetBookById(int id);
        Task<Book> AddBook(string title, string author, string ISBN, string description, DateTime? publicationDate, string genre, int? pageCount, string cover, int userId);
        Task<Book?> GetBookByTitleAndAuthor(string title, string author);
    }

    public class BookService : IBookService
    {
        private AppDbContext dbContext;

        public BookService(AppDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<List<Book>> GetBooks()
        {
            return await dbContext.Books
                .Include(b => b.CreatedByUser)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();
        }

        public async Task<Book?> GetBookById(int id)
        {
            return await dbContext.Books
                .Include(b => b.CreatedByUser)
                .FirstOrDefaultAsync(b => b.Id == id);
        }

        public async Task<Book> AddBook(string title, string author, string ISBN, string description, DateTime? publicationDate, string genre, int? pageCount, string cover, int userId)
        {
            var book = new Book
            {
                Title = title,
                Author = author,
                ISBN = ISBN,
                Description = description,
                PublicationDate = publicationDate?.ToUniversalTime(),
                Genre = genre,
                PageCount = pageCount,
                CoverImageUrl = cover,
                CreatedByUserId = userId,
                CreatedAt = DateTime.UtcNow
            };

            dbContext.Books.Add(book);
            await dbContext.SaveChangesAsync();

            return book;
        }

        public async Task<Book?> GetBookByTitleAndAuthor(string title, string author)
        {
            return await dbContext.Books
                .FirstOrDefaultAsync(b => b.Title.ToLower() == title.ToLower() &&
                                         b.Author.ToLower() == author.ToLower());
        }
    }
}
