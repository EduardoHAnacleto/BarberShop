using BarberShop.Domain.Models;

namespace BarberShop.Application.DTOs;

public class AppointmentRequestDTO
{
    public int Id { get; set; }
    public int WorkerId { get; set; }
    public int CustomerId { get; set; }
    public int ServiceId { get; set; }
    public DateTime ScheduledFor { get; set; }
    public Status Status { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string ExtraDetails { get; set; } = string.Empty;

    /// <summary>
    /// The token POST /api/customers returned with the customer this books
    /// for, when the caller is neither staff nor that customer's own user
    /// (see IAppointmentAccessService.CanBookForCustomerAsync). Read only
    /// when booking; an update ignores it.
    /// </summary>
    public string? BookingToken { get; set; }
}
