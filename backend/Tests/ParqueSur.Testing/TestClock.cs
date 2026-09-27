using ParqueSur.Shared.Time;

namespace ParqueSur.Testing;

/// <summary>
/// Reloj de los tests: un <see cref="TimeProvider"/> que arranca en <see cref="Start"/> (domingo 27/09/2026, 12:00 en
/// Argentina) y avanza 1 ms en cada lectura, para que las operaciones sucesivas de un test tengan instantes distintos y
/// ordenados (listados "más recientes primero", números de socio por fecha de alta). A diferencia de
/// <c>FakeTimeProvider</c>, se puede volver atrás: cada test empieza en <see cref="Start"/>.
/// </summary>
public sealed class TestClock
{
    public static readonly DateTimeOffset Start = new(2026, 9, 27, 15, 0, 0, TimeSpan.Zero);

    public TestClock()
    {
        Club = new ClubClock(Time, ClubClock.FindTimeZone(null));
    }

    /// <summary>El <see cref="TimeProvider"/> que se registra en la aplicación.</summary>
    public SettableTimeProvider Time { get; } = new(Start, TimeSpan.FromMilliseconds(1));

    /// <summary>El reloj del club sobre <see cref="Time"/> (zona horaria de Argentina).</summary>
    public ClubClock Club { get; }

    public DateOnly Today => Club.Today;

    public DateTime UtcNow => Club.UtcNow;

    /// <summary>Vuelve a <see cref="Start"/> (al empezar cada test).</summary>
    public void Reset() => Time.Set(Start);

    /// <summary>Lleva el reloj a un instante UTC.</summary>
    public void SetUtcNow(DateTime utc) => Time.Set(new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)));
}

/// <summary><see cref="TimeProvider"/> con la hora fijada a mano que avanza <c>autoAdvance</c> en cada lectura.</summary>
public sealed class SettableTimeProvider(DateTimeOffset start, TimeSpan autoAdvance) : TimeProvider
{
    private readonly Lock gate = new();
    private DateTimeOffset now = start;

    public override DateTimeOffset GetUtcNow()
    {
        lock (gate)
        {
            var value = now;
            now += autoAdvance;
            return value;
        }
    }

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public void Set(DateTimeOffset value)
    {
        lock (gate)
            now = value;
    }
}
