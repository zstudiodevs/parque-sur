namespace ParqueSur.Members.Contracts.Enums;

/// <summary>
/// Estado de un miembro dentro de su afiliación. Pending → Active / Rejected; Pending/Active → Removed (baja del grupo)
/// o Ended (terminó la afiliación). Pending y Active son estados "vivos".
/// </summary>
public enum MemberStatus
{
    Pending = 1,
    Active = 2,
    Rejected = 3,
    Removed = 4,
    Ended = 5
}
