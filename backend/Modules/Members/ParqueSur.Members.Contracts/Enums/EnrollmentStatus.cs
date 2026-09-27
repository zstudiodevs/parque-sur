namespace ParqueSur.Members.Contracts.Enums;

/// <summary>
/// Estado de una inscripción a un deporte. Pending → Active / Rejected; Pending/Active ⇄ Suspended (mientras la
/// afiliación está suspendida; al reactivarla vuelve al estado anterior); Pending/Active/Suspended → Ended (baja del
/// deporte, del grupo o fin de la afiliación). Pending, Active y Suspended son estados "vivos": reservan el deporte
/// (solo una viva por socio y deporte), pero solo las activas suman a la cuota y solo Pending/Active cuentan como inscriptos.
/// </summary>
public enum EnrollmentStatus
{
    Pending = 1,
    Active = 2,
    Rejected = 3,
    Ended = 4,
    Suspended = 5
}
