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

    /// <summary>
    /// Saves every pending change in one SaveChangesAsync, which EF Core runs
    /// as its own retryable transaction: all of it lands, or none of it.
    ///
    /// There is deliberately no way to open a transaction across several
    /// saves. The context is configured with EnableRetryOnFailure, and that
    /// execution strategy refuses user-initiated transactions outright:
    /// BeginTransaction/Commit as separate calls threw
    /// InvalidOperationException on the first line, every time. Those methods
    /// used to sit on this interface and a caller reached for them, which is
    /// how first-time Google sign-in came to be permanently broken. A later
    /// ExecuteInTransactionAsync wrapper was removed unused: the strategy may
    /// re-run its delegate, which is only safe if the caller re-reads every
    /// precondition inside it, and nothing needed that badly enough to get
    /// it right. Writes that must land together are staged on the context
    /// (linked by navigation properties, not pre-fetched ids) and saved once.
    /// </summary>
    Task<int> SaveAsync();
}
