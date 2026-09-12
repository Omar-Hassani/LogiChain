using System.Linq.Expressions;

namespace LogiChain.Interfaces
{
    public interface IGenericRepository<T> where T : class
    {
        Task<T?> GetByIdAsync(int id);
        Task<IEnumerable<T>> GetAllAsync();

        // جلب البيانات مع إمكانية عمل Include للجداول المرتبطة وفلترة ذكية
        Task<IEnumerable<T>> FindAsync(
            Expression<Func<T, bool>> predicate,
            string[]? includes = null);

        Task AddAsync(T entity);
        void Update(T entity);
        void Delete(T entity);

        // فك تتبع الكائن من الـ EF Tracker لتفادي مشاكل الـ Multi-Instance المزعجة
        void Detach(T entity);
    }
}