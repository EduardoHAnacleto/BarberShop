namespace BarberShop.Application.DTOs;

public class CustomerDTO
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public DateTime? DateOfBirth { get; set; } = DateTime.MinValue!;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
}

/// <summary>
/// What POST /api/customers answers: the new customer, and — for a caller
/// who is not staff — the booking token that lets this visit book for it
/// (IBookingTokenService). Null for staff, who may book for anyone.
///
/// A type of its own rather than a field on CustomerDTO, so the token is in
/// this one response and not in every customer read, and is never bound
/// from a request body.
/// </summary>
public class CreatedCustomerDTO : CustomerDTO
{
    public string? BookingToken { get; set; }

    public static CreatedCustomerDTO From(CustomerDTO customer, string? bookingToken) => new()
    {
        Id = customer.Id,
        Name = customer.Name,
        DateOfBirth = customer.DateOfBirth,
        Email = customer.Email,
        PhoneNumber = customer.PhoneNumber,
        BookingToken = bookingToken,
    };
}
