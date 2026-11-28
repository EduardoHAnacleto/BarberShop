using BarberShop.Application.Common;
using BarberShop.Application.Interfaces;
using BarberShop.Infrastructure.Data;
using BarberShop.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace BarberShop.Infrastructure.UnitOfWork;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;

    public IAppointmentRepository Appointments { get; }
    public ICustomerRepository Customers { get; }
    public IServiceRepository Services { get; }
    public IWorkerRepository Workers { get; }
    public IUserRepository Users { get; }
    public IWorkingHoursRepository WorkingHours { get; }
    public IBusinessScheduleRepository BusinessSchedules { get; }
    public IReviewRepository Reviews { get; }
    public IWaitlistRepository Waitlist { get; }
    public IWorkerScheduleRepository WorkerSchedules { get; }

    public UnitOfWork(AppDbContext context)
    {
        _context = context;
        Appointments = new AppointmentRepository(context);
        Customers = new CustomerRepository(context);
        Services = new ServiceRepository(context);
        Workers = new WorkerRepository(context);
        Users = new UserRepository(context);
        WorkingHours = new WorkingHoursRepository(context);
        BusinessSchedules = new BusinessScheduleRepository(context);
        Reviews = new ReviewRepository(context);
        Waitlist = new WaitlistRepository(context);
        WorkerSchedules = new WorkerScheduleRepository(context);
    }

    public async Task<int> SaveAsync()
    {
        try
        {
            return await _context.SaveChangesAsync();
        }
        catch (Exception ex) when (IsConcurrencyConflict(ex))
        {
            // Translated here, where the provider's error numbers are in
            // scope. The application layer only needs to know that it lost a
            // race, not which engine said so.
            throw new ConcurrencyConflictException(
                "The database aborted this operation to resolve a concurrent conflict.", ex);
        }
    }

    /// <summary>
    /// SQL Server reports a broken lock cycle rather than a data problem:
    /// 1205 is the deadlock victim, 3960 and 41302 are snapshot and
    /// serializable update conflicts.
    /// </summary>
    private static bool IsConcurrencyConflict(Exception ex)
    {
        for (Exception? e = ex; e is not null; e = e.InnerException)
        {
            // 2601/2627 unique index or constraint violation — the booking
            // key rejecting a duplicate slot. 1205 deadlock victim,
            // 3960/41302 snapshot and serializable update conflicts.
            if (e is Microsoft.Data.SqlClient.SqlException sql &&
                sql.Number is 2601 or 2627 or 1205 or 3960 or 41302)
                return true;
        }
        return false;
    }

    public async Task<T> ExecuteInTransactionAsync<T>(
        Func<Task<T>> operation,
        System.Data.IsolationLevel isolationLevel)
    {
        // The retrying execution strategy owns the transaction boundary; a
        // transaction opened outside it throws "does not support
        // user-initiated transactions".
        var strategy = _context.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await _context.Database.BeginTransactionAsync(isolationLevel);
            try
            {
                var result = await operation();
                await tx.CommitAsync();
                return result;
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        });
    }

    public void Dispose() => _context.Dispose();
}
