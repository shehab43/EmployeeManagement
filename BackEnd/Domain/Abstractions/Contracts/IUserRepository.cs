using Domain.Entities.Users;

namespace Domain.Abstractions.Contracts;

public interface IUserRepository : IGenericRepository<User>
{
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
}
