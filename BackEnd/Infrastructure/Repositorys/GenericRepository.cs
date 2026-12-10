using Domain.Abstractions.Contracts;
using Domain.Entities;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Repositorys
{
    public class GenericRepository<TEntity> : IGenericRepository<TEntity> where TEntity : BaseEntity
    {
        private readonly ApplicationDbContext _appDbContext;
        private readonly DbSet<TEntity> _dbSet;

        public GenericRepository(ApplicationDbContext appDbContext)
        {
            _appDbContext = appDbContext;
            _dbSet = appDbContext.Set<TEntity>();
        }

        public async Task<TEntity> AddAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            await _dbSet.AddAsync(entity, cancellationToken);
            return entity;
        }

        public async Task AddRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default)
        {
         
            await _dbSet.AddRangeAsync(entities, cancellationToken);
        }



        public void Delete(TEntity entity)
        {
            var tracked = _dbSet.Local.FirstOrDefault(x => x.Id == entity.Id);
            _dbSet.Remove(tracked ?? entity);
        }

        public async Task<bool> DoesEntityExistAsync(Guid id, CancellationToken cancellationToken) => 
            await _dbSet.AnyAsync(e => e.Id == id, cancellationToken);

        public async Task<bool> AnyAsync(Expression<Func<TEntity, bool>> expression, CancellationToken cancellationToken)
        {
            return await _dbSet.AsNoTracking().AnyAsync(expression,cancellationToken);
        }
        public IQueryable<TEntity> GetAll() => _dbSet.AsNoTracking();

        public IQueryable<TEntity> GetAll(Expression<Func<TEntity, bool>> expression) => GetAll().Where(expression);

        public async Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken cancellationToken = default) =>
            await GetAll().ToListAsync(cancellationToken);

        public async Task<IReadOnlyList<TEntity>> GetAllAsync(Expression<Func<TEntity, bool>> expression, CancellationToken cancellationToken = default) =>
            await GetAll(expression).ToListAsync(cancellationToken);
        public async Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            await GetAll().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        public virtual async Task<TEntity?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
            await _dbSet.AsTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        public async Task<TEntity?> GetFirstOrDefaultAsync(Expression<Func<TEntity, bool>> expression, CancellationToken cancellationToken) =>
            await GetAll(expression).FirstOrDefaultAsync(cancellationToken);

        public void UpdateInclude(TEntity entity, params string[] modifiedProperties)
        {
            var source = _appDbContext.Entry(entity);
            var target = _appDbContext.Entry(_dbSet.Local.FirstOrDefault(x => x.Id == entity.Id) ?? entity);
            if (target.State == EntityState.Detached) target.State = EntityState.Unchanged;

            foreach (var name in modifiedProperties)
            {
                var property = target.Property(name);
                property.CurrentValue = source.Property(name).CurrentValue;
                property.IsModified = true;
            }

        }

    }
}
