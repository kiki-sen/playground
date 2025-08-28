using BookRecommenderApi.Data;
using BookRecommenderApi.Models;
using Microsoft.EntityFrameworkCore;

namespace BookRecommenderApi.Services
{
    public interface IUserService
    {
        Task<User> CreateUser(string email, string passwordHash);
        Task<bool> UserExists(string email);
        Task<User?> GetUserByEmail(string email);
        Task<User?> GetUserById(int id);
        Task<bool> UserBookExists(int userId, int bookId);
        Task<UserBook> AddBookToUserCollection(int userId, int bookId, ReadingStatus readingStatus);
        Task<List<UserBook>> GetUserBooks(int userId);
        Task<UserBook?> GetUserBookById(int userId, int userBookId);
        void UpdateUserBook(int userBookId, ReadingStatus? readingStatus, int? rating, string? review, DateTime? dateStarted, DateTime? dateFinished);
        Task<bool> RemoveUserBookById(int userBookId, int userId);
        Task<List<UserBook>> GetReadingHistory(int userId);
    }

    public class UserService : IUserService
    {
        private AppDbContext dbContext;

        public UserService(AppDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<User> CreateUser(string email, string passwordHash)
        {
            var user = new User
            {
                Email = email.ToLower(),
                PasswordHash = passwordHash,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            dbContext.Users.Add(user);
            await dbContext.SaveChangesAsync();

            return user;
        }

        public async Task<bool> UserExists(string email)
        {
            return await dbContext.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower()) != null;
        }

        public async Task<User?> GetUserByEmail(string email)
        {
            return await dbContext.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower());
        }

        public async Task<User?> GetUserById(int id)
        {
            return await dbContext.Users.FirstOrDefaultAsync(u => u.Id == id);
        }
        
        public async Task<bool> UserBookExists(int userId, int bookId)
        {
            return await dbContext.UserBooks.FirstOrDefaultAsync(ub => ub.UserId == userId && ub.BookId == bookId) != null;
        }

        public async Task<UserBook> AddBookToUserCollection(int userId, int bookId, ReadingStatus readingStatus)
        {
            // Check if user already has this book
            var existingUserBook = await dbContext.UserBooks.FirstOrDefaultAsync(ub => ub.UserId == userId && ub.BookId == bookId);
            if (existingUserBook != null)
            {
                // Update existing book's status
                existingUserBook.ReadingStatus = readingStatus;
                existingUserBook.UpdatedAt = DateTime.UtcNow;

                // Set dates based on new status
                if (readingStatus == ReadingStatus.Reading && existingUserBook.DateStarted == null)
                {
                    existingUserBook.DateStarted = DateTime.UtcNow;
                }
                else if (readingStatus == ReadingStatus.Read)
                {
                    existingUserBook.DateFinished = DateTime.UtcNow;
                    if (existingUserBook.DateStarted == null)
                    {
                        existingUserBook.DateStarted = DateTime.UtcNow;
                    }
                }
                else if (readingStatus == ReadingStatus.ToRead)
                {
                    // Reset dates when marking as "want to read"
                    existingUserBook.DateStarted = null;
                    existingUserBook.DateFinished = null;
                }

                return existingUserBook;
            } 

            var userBook = new UserBook
            {
                UserId = userId,
                BookId = bookId,
                ReadingStatus = readingStatus,
                AddedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            dbContext.UserBooks.Add(userBook);
            await dbContext.SaveChangesAsync();

            return userBook;
        }

        public async Task<List<UserBook>> GetUserBooks(int userId)
        {
            return await dbContext.UserBooks
                .Include(ub => ub.Book)
                .ThenInclude(b => b.CreatedByUser)
                .Where(ub => ub.UserId == userId)
                .OrderByDescending(ub => ub.AddedAt)
                .ToListAsync();
        }

        public async Task<UserBook?> GetUserBookById(int userId, int userBookId)
        {
            return await dbContext.UserBooks
                .Include(ub => ub.Book)
                .ThenInclude(b => b.CreatedByUser)
                .FirstOrDefaultAsync(ub => ub.Id == userBookId && ub.UserId == userId);
        }

        public async void UpdateUserBook(int userBookId, ReadingStatus? readingStatus, int? rating, string? review, DateTime? dateStarted, DateTime? dateFinished)
        {
            var userBook = await dbContext.UserBooks.FirstOrDefaultAsync(ub => ub.Id == userBookId);

            // Update fields if provided
            if (readingStatus.HasValue)
                userBook.ReadingStatus = readingStatus.Value;
            if (rating.HasValue)
                userBook.Rating = rating.Value;
            if (review != null)
                userBook.Review = review;
            if (dateStarted.HasValue)
                userBook.DateStarted = dateStarted.Value;

            // Handle DateFinished - allow explicit null to clear the field
            if (dateFinished.HasValue)
                userBook.DateFinished = dateFinished.Value;
            else if (readingStatus.HasValue && readingStatus.Value != ReadingStatus.Read)
                userBook.DateFinished = null; // Clear when not marking as read

            userBook.UpdatedAt = DateTime.UtcNow;

            await dbContext.SaveChangesAsync();
        }

        public async Task<bool> RemoveUserBookById(int userBookId, int userId)
        {
            var userBook = await dbContext.UserBooks.FirstOrDefaultAsync(ub => ub.Id == userBookId && ub.UserId == userId);
            if (userBook != null)
            {
                dbContext.UserBooks.Remove(userBook);
                await dbContext.SaveChangesAsync();

                return true;
            }

            return false;
        }

        public async Task<List<UserBook>> GetReadingHistory(int userId)
        {
            var userBooks = await GetUserBooks(userId);
            return [.. userBooks
                .Where(ub => ub.UserId == userId &&
                            (ub.ReadingStatus == ReadingStatus.Read || ub.ReadingStatus == ReadingStatus.Reading))
                .OrderByDescending(ub => ub.UpdatedAt)];
        }
    }
}
