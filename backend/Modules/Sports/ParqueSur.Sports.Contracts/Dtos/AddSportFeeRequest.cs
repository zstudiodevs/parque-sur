namespace ParqueSur.Sports.Contracts.Dtos;

public record AddSportFeeRequest(
    decimal Amount,
    DateOnly ValidFrom);
