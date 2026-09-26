namespace ParqueSur.Shared.ResultPattern;

/// <summary>Tipo de fallo de una operación, para que la API elija el código HTTP.</summary>
public enum OperationErrorType
{
    None = 0,
    Validation = 1,
    NotFound = 2,
    Conflict = 3,
    Forbidden = 4
}
