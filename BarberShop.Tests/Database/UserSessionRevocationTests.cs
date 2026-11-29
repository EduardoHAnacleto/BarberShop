using AutoMapper;
using BarberShop.Application.DTOs;
using BarberShop.Application.Interfaces;
using BarberShop.Application.Services;
using BarberShop.Domain.Enums;
using BarberShop.Domain.Models;
using BarberShop.Tests.Helpers;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace BarberShop.Tests.Database;

/// <summary>
/// What a token holder sees when an admin deactivates or deletes their
/// account: the check every authenticated request makes
/// (SecurityStampService.ValidateAsync, from OnTokenValidated) must refuse
/// their token on the very next request — while the stamp it read a moment
/// ago is still in the cache — and must go on refusing it after the account
/// is reactivated.
///
/// Through the real services, a real database (SQLite) and one cache shared
/// by every request, as Redis is. Each request gets its own unit of work, as
/// it does in the API, so nothing is answered from a context that saw the
/// user before the change.
/// </summary>
public sealed class UserSessionRevocationTests : IDisposable
{
    private readonly SqliteTestDatabase _db = new();
    private readonly PausableCache _redis = new(new InMemoryRedisService());

    /// <summary>
    /// The shared cache, able to hold the next stamp check at the moment it
    /// stores what it read from the database — to put a deactivation or a
    /// delete in between.
    /// </summary>
    private sealed class PausableCache(IRedisService inner) : IRedisService
    {
        private TaskCompletionSource? _reached;
        private TaskCompletionSource? _release;

        public (Task Reached, TaskCompletionSource Release) HoldNextStampStore()
        {
            _reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            return (_reached.Task, _release);
        }

        public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null)
        {
            if (key.StartsWith("users:stamp:", StringComparison.Ordinal) && _release is { } release)
            {
                _release = null;
                _reached!.SetResult();
                await release.Task;
            }

            await inner.SetAsync(key, value, expiry);
        }

        public Task<T?> GetAsync<T>(string key) => inner.GetAsync<T>(key);
        public Task RemoveAsync(string key) => inner.RemoveAsync(key);
        public Task InvalidateByPrefixAsync(string prefix) => inner.InvalidateByPrefixAsync(prefix);
        public Task<long> GetPrefixVersionAsync(string prefix) => inner.GetPrefixVersionAsync(prefix);
    }
    private readonly IMapper _mapper = new MapperConfiguration(
        cfg => cfg.AddProfile<MappingProfile>(), NullLoggerFactory.Instance).CreateMapper();

    public void Dispose() => _db.Dispose();

    private const string Email = "emily@example.com";

    private async Task<(int Id, string Stamp)> SeedUserAsync()
    {
        using var context = _db.NewContext();
        var user = new User
        {
            Email = Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("password123"),
            UserRole = UserRoles.Client,
            IsActive = true,
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return (user.Id, user.SecurityStamp);
    }

    private async Task<string> StoredStampAsync(int userId)
    {
        using var context = _db.NewContext();
        return (await context.Users.AsNoTracking().SingleAsync(u => u.Id == userId)).SecurityStamp;
    }

    // One authenticated request carrying a token with this stamp.
    private async Task<bool> TokenIsAcceptedAsync(int userId, string stamp)
    {
        using var uow = _db.NewUnitOfWork();
        var stamps = new SecurityStampService(uow, _redis, NullLogger<SecurityStampService>.Instance);
        return await stamps.ValidateAsync(userId, stamp);
    }

    // One admin request to the users endpoints.
    private async Task AsAdminAsync(Func<UsersService, Task> action)
    {
        using var uow = _db.NewUnitOfWork();
        var stamps = new SecurityStampService(uow, _redis, NullLogger<SecurityStampService>.Instance);
        var users = new UsersService(
            uow, _mapper, _redis, new Mock<INotificationPublisher>().Object,
            NullLogger<UsersService>.Instance, stamps);
        await action(users);
    }

    // The admin users form saving the account with its email and password
    // left as they are.
    private static UserRequestDTO Edit(bool isActive) => new()
    {
        Email = Email,
        PasswordHash = "",
        UserRole = UserRoles.Client,
        IsActive = isActive,
    };

    [Fact]
    public async Task Deactivating_RefusesTheUsersTokenAtOnce_ThoughItsStampIsCached()
    {
        var (id, stamp) = await SeedUserAsync();
        (await TokenIsAcceptedAsync(id, stamp)).Should().BeTrue("and its stamp is now cached");

        await AsAdminAsync(users => users.Update(id, Edit(isActive: false)));

        (await TokenIsAcceptedAsync(id, stamp)).Should().BeFalse();
    }

    [Fact]
    public async Task Reactivating_DoesNotBringTheOldTokenBack()
    {
        var (id, stamp) = await SeedUserAsync();
        await TokenIsAcceptedAsync(id, stamp);

        await AsAdminAsync(users => users.Update(id, Edit(isActive: false)));
        await AsAdminAsync(users => users.Update(id, Edit(isActive: true)));

        (await TokenIsAcceptedAsync(id, stamp)).Should().BeFalse();
        // Signing in again gives a token with the stamp the account has now,
        // and that one works.
        (await TokenIsAcceptedAsync(id, await StoredStampAsync(id))).Should().BeTrue();
    }

    [Fact]
    public async Task Deleting_RefusesTheUsersTokenAtOnce_ThoughItsStampIsCached()
    {
        var (id, stamp) = await SeedUserAsync();
        (await TokenIsAcceptedAsync(id, stamp)).Should().BeTrue("and its stamp is now cached");

        await AsAdminAsync(users => users.Delete(id));

        (await TokenIsAcceptedAsync(id, stamp)).Should().BeFalse();
    }

    // The window the cache leaves open. A request reads the user — still
    // active — from the database just before the deactivation commits, and
    // stores that stamp in the cache just after it. The "users" list
    // invalidation every user write makes also sweeps the stamp keys, which
    // is why the tests above passed even before deactivation revoked
    // anything; but a sweep that runs before the store cannot remove it.
    // Without the stamp's own version bump the stored stamp was the answer
    // for the rest of its TTL, and the deactivated user's token went on
    // working. The racing request itself may still say yes — it read the row
    // first — but no request after the deactivation may.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ARequestThatReadTheUserBeforeTheChange_DoesNotKeepTheTokenAlivePastIt(bool delete)
    {
        var (id, stamp) = await SeedUserAsync();

        var (reached, release) = _redis.HoldNextStampStore();
        var racingRequest = TokenIsAcceptedAsync(id, stamp);
        await reached;

        await AsAdminAsync(users => delete ? users.Delete(id) : users.Update(id, Edit(isActive: false)));

        release.SetResult();
        (await racingRequest).Should().BeTrue("it read the user before the change");

        (await TokenIsAcceptedAsync(id, stamp)).Should().BeFalse();
    }

    [Fact]
    public async Task AnEditThatLeavesTheAccountActive_KeepsTheTokenWorking()
    {
        var (id, stamp) = await SeedUserAsync();
        await TokenIsAcceptedAsync(id, stamp);

        await AsAdminAsync(users => users.Update(id, Edit(isActive: true)));

        (await TokenIsAcceptedAsync(id, stamp)).Should().BeTrue();
    }
}
