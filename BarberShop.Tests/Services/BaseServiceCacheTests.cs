using BarberShop.Application.Interfaces;
using BarberShop.Application.Services;
using BarberShop.Tests.Helpers;
using FluentAssertions;
using Moq;

namespace BarberShop.Tests.Services;

public class BaseServiceCacheTests
{
    // =========================
    // SETUP
    // =========================

    // BaseService is abstract and its cache helpers are protected; this
    // exposes them unchanged, under the key and prefix the appointments
    // list uses.
    private sealed class AppointmentsCache(IRedisService redis, INotificationPublisher notifications)
        : BaseService(redis, notifications)
    {
        public Task<List<string>?> GetListAsync(Func<Task<List<string>?>> load)
            => GetCachedAsync("appointments:all", load);

        public Task InvalidateAsync()
            => InvalidateAndNotifyAsync("appointments", "AppointmentsChanged");
    }

    private readonly AppointmentsCache _sut;

    public BaseServiceCacheTests()
    {
        var notifications = new Mock<INotificationPublisher>();
        notifications.Setup(n => n.PublishAsync(It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        _sut = new AppointmentsCache(new InMemoryRedisService(), notifications.Object);
    }

    private static Func<Task<List<string>?>> LoadFrom(List<string> table)
        => () => Task.FromResult<List<string>?>(table.ToList());

    // =========================
    // GET CACHED
    // =========================
    [Fact]
    public async Task GetCached_OnAMiss_LoadsOnceThenServesTheStoredCopy()
    {
        var loads = 0;
        Task<List<string>?> Load()
        {
            loads++;
            return Task.FromResult<List<string>?>(["first"]);
        }

        var miss = await _sut.GetListAsync(Load);
        var hit = await _sut.GetListAsync(Load);

        miss.Should().Equal("first");
        hit.Should().Equal("first");
        loads.Should().Be(1);
    }

    [Fact]
    public async Task GetCached_AfterAnInvalidation_LoadsAgain()
    {
        var table = new List<string> { "first" };
        await _sut.GetListAsync(LoadFrom(table));

        table.Add("second");
        await _sut.InvalidateAsync();

        var afterWrite = await _sut.GetListAsync(LoadFrom(table));

        afterWrite.Should().Equal("first", "second");
    }

    // The race behind the admin list that kept missing a booking that
    // existed: a reader loads the list, a write commits and invalidates,
    // and only then does the reader store what it loaded. With plain
    // cache-aside that pre-write list was the cache's answer until it
    // expired. The reader's own answer may be old — it raced the write —
    // but the next read, the refetch the write's push sets off, must not be.
    [Fact]
    public async Task GetCached_ReaderThatLoadedBeforeAWrite_DoesNotLeaveItsListBehind()
    {
        var table = new List<string> { "first" };
        var readerHasLoaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseReader = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        // Reads the table, then pauses before it gets to store the result.
        var slowRead = _sut.GetListAsync(async () =>
        {
            var loaded = table.ToList();
            readerHasLoaded.SetResult();
            await releaseReader.Task;
            return loaded;
        });
        await readerHasLoaded.Task;

        // The write, committed and invalidated while the reader is paused.
        table.Add("second");
        await _sut.InvalidateAsync();

        // The reader resumes and stores the list it loaded before the write.
        releaseReader.SetResult();
        (await slowRead).Should().Equal("first");

        var next = await _sut.GetListAsync(LoadFrom(table));

        next.Should().Equal("first", "second");
    }
}
