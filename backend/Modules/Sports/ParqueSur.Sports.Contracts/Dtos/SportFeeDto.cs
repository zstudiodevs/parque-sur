namespace ParqueSur.Sports.Contracts.Dtos;

public record SportFeeDto(
    Guid Id,
    decimal Amount,
    DateOnly ValidFrom);
