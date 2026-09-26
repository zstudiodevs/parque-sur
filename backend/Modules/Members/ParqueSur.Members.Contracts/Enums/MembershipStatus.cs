namespace ParqueSur.Members.Contracts.Enums;

/// <summary>
/// Estado de una afiliación. Pending → Active / Rejected / Withdrawn; Active ⇄ Suspended; Active/Suspended → Cancelled.
/// Pending, Active y Suspended son estados "vivos": un usuario solo puede estar en una afiliación viva.
/// </summary>
public enum MembershipStatus
{
    Pending = 1,
    Active = 2,
    Suspended = 3,
    Rejected = 4,
    Withdrawn = 5,
    Cancelled = 6
}
