namespace ParqueSur.Shared.Infrastructure.Jobs;

/// <summary>
/// Un proceso que se ejecuta cada cierto tiempo (limpieza, recordatorios…). Cada ejecución corre en un scope nuevo y
/// tiene que ser <b>idempotente</b>: decide qué hacer según el reloj del club y lo ya hecho (p. ej. marca lo avisado),
/// así que correrlo de más no repite nada y correrlo tarde recupera lo pendiente.
/// </summary>
public interface IRecurringJob
{
    /// <summary>Hace el trabajo pendiente y devuelve cuántas cosas procesó (para el log).</summary>
    Task<int> RunAsync(CancellationToken cancellationToken);
}
