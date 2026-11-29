using BarberShop.Application.Common;
using BarberShop.Application.DTOs;
using BarberShop.Domain.Models;

namespace BarberShop.Application.Interfaces;

public interface IAppointmentsService
{
    Task<List<AppointmentResponseDTO>> GetAllAsync();
    Task<PagedResult<AppointmentResponseDTO>> GetAllAsync(PaginationParams pagination);
    Task<AppointmentResponseDTO?> GetByIdAsync(int id);

    Task<Result<AppointmentResponseDTO>> Create(AppointmentRequestDTO dto);
    Task<Result<RecurringAppointmentResultDTO>> CreateRecurring(RecurringAppointmentRequestDTO dto);
    /// <param name="canChangeStatus">
    /// False keeps the stored status whatever the body says. The controller
    /// passes IAppointmentAccessService.CanChangeStatusAsync: a customer may
    /// PUT their own booking to reschedule it, but not to mark it Completed.
    /// </param>
    Task<Result<AppointmentResponseDTO>> Update(int id, AppointmentRequestDTO dto, bool canChangeStatus);
    Task<Result<AppointmentResponseDTO>> ChangeStatus(int id, Status status);
    Task<Result<AppointmentResponseDTO>> Delete(int id);

    Task<List<AppointmentResponseDTO>> GetByDateRange(DateTime start, DateTime end);
    Task<List<AppointmentResponseDTO>> GetByWorker(int workerId);
    Task<List<AppointmentResponseDTO>> GetByCustomer(int customerId);
    Task<List<AppointmentResponseDTO>> GetByService(int serviceId);
    Task<List<AppointmentResponseDTO>> GetByStatus(Status status);

    Task<Result<List<AppointmentResponseDTO>>> DelayAppointments(List<int> idList, TimeSpan time);
    Task<Result<List<AppointmentResponseDTO>>> CancelAppointments(List<int> idList);
}
