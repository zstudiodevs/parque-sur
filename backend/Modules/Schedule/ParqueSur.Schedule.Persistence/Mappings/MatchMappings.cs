using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Schedule.Domain.Entities;

namespace ParqueSur.Schedule.Persistence.Mappings;

internal static class MatchMappings
{
    public static MatchDataDto ToDto(this Match match) => new(
        match.Id,
        match.SportId,
        match.CategoryId,
        match.StartsAt,
        match.MeetAt,
        match.Opponent,
        match.IsHome,
        match.Location,
        match.Notes,
        match.Status,
        match.CancelledAt,
        match.CreatedByUserId,
        [.. match.Callups.Select(c => new CallupDataDto(c.MemberId, c.Response, c.RespondedAt, c.RespondedByUserId, c.Note))]);
}
