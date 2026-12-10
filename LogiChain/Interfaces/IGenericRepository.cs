using System.Linq.Expressions;

namespace LogiChain.Interfaces
{
    public interface IGenericRepository<T> where T : class
    {
        Task<T?> GetByIdAsync(int id);
        Task<IReadOnlyList<T>> GetAllAsync();

        Task<IReadOnlyList<T>> FindAsync(
            Expression<Func<T, bool>> predicate,
            string[]? includes = null);

        Task<bool> AnyAsync(Expression<Func<T, bool>> predicate);

        // Composable query for projections, paging and aggregates
        IQueryable<T> Query();

        Task AddAsync(T entity);
        void Update(T entity);
        void Delete(T entity);
    }
}
