namespace ParqueSur.Schedule.Domain.Entities;

/// <summary>Una categoría (de Sports: aquí solo su Id) a la que va dirigido un evento.</summary>
internal class SportEventCategory
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid EventId { get; private set; }
    public Guid CategoryId { get; private set; }

    private SportEventCategory() { }

    internal static SportEventCategory Create(Guid eventId, Guid categoryId) => new() { EventId = eventId, CategoryId = categoryId };
}
