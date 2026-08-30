using Application.Common;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Seed
{
    public static class AdminAccountSeeder
    {
        private const string AdminEmail = "admin@gmail.com";
        private const string AdminPassword = "admin";
        private const string AdminRoleCode = "ADMIN";
        private const string UserRoleCode = "USER";

        public static async Task SeedAsync(
            AppDbContext context,
            ILogger logger,
            CancellationToken cancellationToken = default)
        {
            var now = VietnamTime.Now;
            var userRole = await context.Roles
                .FirstOrDefaultAsync(x => x.Code == UserRoleCode, cancellationToken);

            if (userRole == null)
            {
                await context.Roles.AddAsync(new Role
                {
                    Id = Guid.NewGuid(),
                    Code = UserRoleCode,
                    Name = "User",
                    Description = "Default application user",
                    IsActive = true,
                    IsDeleted = false,
                    CreatedDate = now
                }, cancellationToken);
            }
            else if (userRole.IsDeleted || !userRole.IsActive)
            {
                userRole.IsDeleted = false;
                userRole.IsActive = true;
                userRole.ModifiedDate = now;
            }

            var adminRole = await context.Roles
                .FirstOrDefaultAsync(
                    x => x.Code == AdminRoleCode,
                    cancellationToken);

            if (adminRole == null)
            {
                adminRole = new Role
                {
                    Id = Guid.NewGuid(),
                    Code = AdminRoleCode,
                    Name = "Administrator",
                    Description = "System administrator",
                    IsActive = true,
                    IsDeleted = false,
                    CreatedDate = now
                };

                await context.Roles.AddAsync(adminRole, cancellationToken);
            }
            else if (adminRole.IsDeleted || !adminRole.IsActive)
            {
                adminRole.IsDeleted = false;
                adminRole.IsActive = true;
                adminRole.ModifiedDate = now;
            }

            var adminAccount = await context.Users
                .Include(x => x.Role)
                .FirstOrDefaultAsync(
                    x => x.Email == AdminEmail,
                    cancellationToken);

            if (adminAccount == null)
            {
                PasswordHasher.CreateHash(
                    AdminPassword,
                    out var passwordHash,
                    out var passwordSalt);

                adminAccount = new UserAccount
                {
                    Id = Guid.NewGuid(),
                    Email = AdminEmail,
                    FullName = "Administrator",
                    PasswordHash = passwordHash,
                    PasswordSalt = passwordSalt,
                    RoleId = adminRole.Id,
                    MustChangePassword = false,
                    TokenVersion = 0,
                    IsActive = true,
                    IsDeleted = false,
                    CreatedDate = now
                };

                await context.Users.AddAsync(adminAccount, cancellationToken);
                logger.LogInformation("Default ADMIN account {AdminEmail} was created.", AdminEmail);
            }
            else if (!string.Equals(
                adminAccount.Role?.Code,
                AdminRoleCode,
                StringComparison.OrdinalIgnoreCase))
            {
                PasswordHasher.CreateHash(
                    AdminPassword,
                    out var passwordHash,
                    out var passwordSalt);

                adminAccount.PasswordHash = passwordHash;
                adminAccount.PasswordSalt = passwordSalt;
                adminAccount.RoleId = adminRole.Id;
                adminAccount.MustChangePassword = false;
                adminAccount.TokenVersion++;
                adminAccount.IsActive = true;
                adminAccount.IsDeleted = false;
                adminAccount.ModifiedDate = now;

                logger.LogWarning(
                    "Existing account {AdminEmail} was reassigned to the ADMIN role.",
                    AdminEmail);
            }
            else if (adminAccount.IsDeleted || !adminAccount.IsActive)
            {
                adminAccount.IsDeleted = false;
                adminAccount.IsActive = true;
                adminAccount.ModifiedDate = now;
                logger.LogInformation("Default ADMIN account {AdminEmail} was reactivated.", AdminEmail);
            }

            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
