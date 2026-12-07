using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Schedule.Domain.Entities;

namespace ParqueSur.Schedule.Persistence.Mappings;

internal static class SportEventMappings
{
    public static SportEventDataDto ToDto(this SportEvent sportEvent) => new(
        sportEvent.Id,
        sportEvent.SportId,
        [.. sportEvent.Categories.Select(c => c.CategoryId)],
        sportEvent.Title,
        sportEvent.Description,
        sportEvent.StartsAt,
        sportEvent.EndsAt,
        sportEvent.Location,
        sportEvent.Status,
        sportEvent.CancelledAt,
        sportEvent.CreatedByUserId,
        [.. sportEvent.Responses.Select(r => new SportEventResponseDataDto(r.MemberId, r.Response, r.RespondedAt, r.RespondedByUserId))]);
}
