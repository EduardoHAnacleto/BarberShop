namespace BarberShop.Application.Common;

/// <summary>
/// Two requests tried to change the same thing at once and the database
/// aborted one of them to break the tie.
///
/// This is not a fault: it means the caller lost a race it was always allowed
/// to enter, and the right answer is usually the same one it would have got
/// by arriving a moment later ("that slot is taken"). It exists so the
/// application layer can say that without referencing a database driver —
/// the translation from provider-specific error numbers lives in
/// Infrastructure, where those types belong.
/// </summary>
public sealed class ConcurrencyConflictException : Exception
{
    public ConcurrencyConflictException(string message, Exception inner)
        : base(message, inner) { }
}
