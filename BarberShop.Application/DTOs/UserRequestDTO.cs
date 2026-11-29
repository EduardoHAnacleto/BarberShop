using BarberShop.Domain.Enums;

namespace BarberShop.Application.DTOs;

public class UserRequestDTO
{
    public int Id { get; set; }
    public int? CustomerId { get; set; }
    public int? WorkerId { get; set; }
    public string Email { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;

    // Null when the body leaves it out, and an update then keeps the role
    // the user has. It used to be the plain enum, so an omitted role was its
    // default, Client: a PUT that did not mention it demoted whoever it
    // edited. A create that leaves it out makes a client (see
    // UsersService.Create).
    public UserRoles? UserRole { get; set; }

    // Null when the body leaves it out, and an update then keeps the account
    // as it is. It used to be a bool that defaulted to true, so a PUT that
    // did not mention isActive — an API client changing only the role, say —
    // quietly reactivated an account an admin had switched off. A create
    // that leaves it out makes an active account (see UsersService.Create).
    public bool? IsActive { get; set; }

    // No CreatedAt: when the account was made is the server's to record, not
    // the client's to say. It was here, defaulting to now, and mapped onto
    // the user, so every edit through the admin users form — which never
    // sends it — reset the account's creation date to the moment of the
    // edit. The mapping ignores it as well (see MappingProfile).
    public DateTime? LockoutEnd { get; set; }
}
