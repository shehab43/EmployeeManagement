using Domain.Abstractions.Contracts;
using Domain.Entities.Users;
using Infrastructure.Database;

namespace Infrastructure.Repositorys;

internal sealed class UserRepository : GenericRepository<User>, IUserRepository
{
    public UserRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        await GetFirstOrDefaultAsync(
            user => user.Email.ToLower() == email.ToLower(),
            cancellationToken);
}
