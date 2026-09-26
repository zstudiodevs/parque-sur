namespace ParqueSur.Members.Contracts.Enums;

/// <summary>
/// Estado de una inscripción a un deporte. Pending → Active / Rejected; Pending/Active → Ended (baja del deporte, del
/// grupo o fin de la afiliación). Pending y Active son estados "vivos": solo una viva por socio y deporte.
/// </summary>
public enum EnrollmentStatus
{
    Pending = 1,
    Active = 2,
    Rejected = 3,
    Ended = 4
}
