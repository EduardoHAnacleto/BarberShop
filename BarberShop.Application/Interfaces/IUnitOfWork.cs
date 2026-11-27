namespace BarberShop.Application.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IAppointmentRepository Appointments { get; }
    ICustomerRepository Customers { get; }
    IServiceRepository Services { get; }
    IWorkerRepository Workers { get; }
    IUserRepository Users { get; }
    IWorkingHoursRepository WorkingHours { get; }
    IBusinessScheduleRepository BusinessSchedules { get; }
    IReviewRepository Reviews { get; }
    IWaitlistRepository Waitlist { get; }
    IWorkerScheduleRepository WorkerSchedules { get; }

    Task<int> SaveAsync();
    Task BeginTransactionAsync();

    /// <summary>
    /// Runs <paramref name="operation"/> inside one transaction at the given
    /// isolation level, committing on success and rolling back on failure.
    ///
    /// Needed for check-then-insert guards: booking reads "is this slot free"
    /// and then inserts, and at the default READ COMMITTED two concurrent
    /// requests both read "free" before either writes. Serializable makes the
    /// read take a range lock so the second one waits.
    ///
    /// Not BeginTransaction/Commit as separate calls: the context is
    /// configured with EnableRetryOnFailure, and its execution strategy
    /// refuses user-initiated transactions unless the whole unit can be
    /// retried as one. The operation may therefore run more than once, so it
    /// must be safe to repeat — re-reading its own preconditions, not
    /// carrying state from a previous attempt.
    /// </summary>
    Task<T> ExecuteInTransactionAsync<T>(
        Func<Task<T>> operation,
        System.Data.IsolationLevel isolationLevel);
    Task CommitAsync();
    Task RollbackAsync();
}
