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

    /// <summary>
    /// Runs <paramref name="operation"/> inside one transaction at the given
    /// isolation level, committing on success and rolling back on failure.
    ///
    /// This is the only way to span several writes in one transaction here.
    /// The context is configured with EnableRetryOnFailure, and that
    /// execution strategy refuses user-initiated transactions outright:
    /// BeginTransaction/Commit as separate calls throw
    /// InvalidOperationException on the first line, every time. Those three
    /// methods used to sit on this interface and a caller reached for them,
    /// which is how first-time Google sign-in came to be permanently broken.
    ///
    /// The operation may run more than once, so it must be safe to repeat:
    /// re-read its own preconditions, and carry no state from a previous
    /// attempt (map entities inside the delegate, not outside it).
    ///
    /// For a single SaveChangesAsync you need none of this — EF Core already
    /// wraps one call in its own retryable transaction.
    /// </summary>
    Task<T> ExecuteInTransactionAsync<T>(
        Func<Task<T>> operation,
        System.Data.IsolationLevel isolationLevel);
}
