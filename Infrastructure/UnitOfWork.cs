using Application;
using Application.Repository;
using Infrastructure.Repositories;

namespace Infrastructure
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly AppDbContext _context;
        public IUserAccountRepository UserAccounts { get; }
        public IRoleRepository Roles { get; }
        public IEmailVerificationRepository EmailVerifications { get; }

        public UnitOfWork(AppDbContext context)
        {
            _context = context;
            UserAccounts = new UserAccountRepository(context);
            Roles = new RoleRepository(context);
            EmailVerifications = new EmailVerificationRepository(context);
        }

        public async Task SaveChangeAsync()
        {
            await _context.SaveChangesAsync();
        }

        public Task<T> ExecuteScalarAsync<T>(string sql)
        {
            throw new NotImplementedException();
        }

        public Task ExecuteRawSqlAsync(string sql)
        {
            throw new NotImplementedException();
        }
    }
}
