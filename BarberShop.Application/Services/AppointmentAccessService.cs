using BarberShop.Application.Interfaces;

namespace BarberShop.Application.Services;

public class AppointmentAccessService : IAppointmentAccessService
{
    private readonly IUnitOfWork _uow;

    public AppointmentAccessService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<bool> CanViewCustomerAsync(int callerUserId, bool isAdmin, int customerId)
    {
        if (isAdmin) return true;

        var user = await _uow.Users.GetByIdAsync(callerUserId);
        return user?.CustomerId == customerId;
    }

    public async Task<bool> CanViewWorkerAsync(int callerUserId, bool isAdmin, int workerId)
    {
        if (isAdmin) return true;

        var user = await _uow.Users.GetByIdAsync(callerUserId);
        return user?.WorkerId == workerId;
    }

    public async Task<bool> CanMutateAsync(
        int callerUserId, bool isAdmin, IEnumerable<int> appointmentIds)
    {
        if (isAdmin) return true;

        var user = await _uow.Users.GetByIdAsync(callerUserId);
        if (user == null) return false;

        // A caller may act on an appointment only if they own it: clients as
        // the appointment's customer, workers as the assigned worker. The whole
        // batch must be owned — a single foreign id denies the request.
        foreach (var id in appointmentIds)
        {
            var appointment = await _uow.Appointments.GetByIdAsync(id);
            if (appointment == null)
                return false;

            var ownsAsCustomer = user.CustomerId.HasValue
                && appointment.CustomerId == user.CustomerId.Value;
            var ownsAsWorker = user.WorkerId.HasValue
                && appointment.WorkerId == user.WorkerId.Value;

            if (!ownsAsCustomer && !ownsAsWorker)
                return false;
        }

        return true;
    }

    public async Task<bool> CanChangeStatusAsync(int callerUserId, bool isAdmin, int appointmentId)
    {
        if (isAdmin) return true;

        // The status is the shop's record of what happened, and other things
        // are built on it: Completed counts as revenue and as a loyalty visit,
        // and is what makes an appointment reviewable. So it is the barber's
        // to set, not the customer's — owning the booking as its customer
        // lets you reschedule or cancel it, not declare it done.
        var user = await _uow.Users.GetByIdAsync(callerUserId);
        if (user?.WorkerId is not { } workerId) return false;

        var appointment = await _uow.Appointments.GetByIdAsync(appointmentId);
        return appointment?.WorkerId == workerId;
    }
}
