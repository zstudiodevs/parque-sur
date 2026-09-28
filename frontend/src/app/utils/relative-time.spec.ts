import { formatRelativeTime, parseUtc } from './relative-time';

describe('formatRelativeTime', () => {
  // Mediodía del 27/09/2026 en la zona del navegador de los tests
  const now = new Date(2026, 8, 27, 12, 0, 0);
  const ago = (ms: number) => new Date(now.getTime() - ms).toISOString();

  it('says "recién" under a minute', () => {
    expect(formatRelativeTime(ago(30_000), now)).toBe('recién');
  });

  it('counts minutes and hours', () => {
    expect(formatRelativeTime(ago(5 * 60_000), now)).toBe('hace 5 minutos');
    expect(formatRelativeTime(ago(3 * 3_600_000), now)).toBe('hace 3 horas');
  });

  it('uses calendar days: "ayer" is the previous day', () => {
    const yesterdayLate = new Date(2026, 8, 26, 23, 0, 0);
    // 13 h antes, pero del día anterior
    expect(formatRelativeTime(yesterdayLate.toISOString(), now)).toBe('hace 13 horas');
    const yesterdayMorning = new Date(2026, 8, 26, 8, 0, 0);
    expect(formatRelativeTime(yesterdayMorning.toISOString(), now)).toBe('ayer');
    expect(formatRelativeTime(new Date(2026, 8, 23, 8, 0, 0).toISOString(), now)).toBe(
      'hace 4 días',
    );
  });

  it('shows the date from a week on', () => {
    expect(formatRelativeTime(new Date(2026, 8, 10, 8, 0, 0).toISOString(), now)).toBe(
      '10/09/2026',
    );
  });
});

describe('parseUtc', () => {
  it('reads instants without zone as UTC', () => {
    expect(parseUtc('2026-09-27T15:00:00').toISOString()).toBe('2026-09-27T15:00:00.000Z');
    expect(parseUtc('2026-09-27T15:00:00.1234567').getTime()).toBe(
      Date.UTC(2026, 8, 27, 15, 0, 0, 123),
    );
  });

  it('keeps an explicit zone', () => {
    expect(parseUtc('2026-09-27T15:00:00Z').toISOString()).toBe('2026-09-27T15:00:00.000Z');
    expect(parseUtc('2026-09-27T12:00:00-03:00').toISOString()).toBe('2026-09-27T15:00:00.000Z');
  });
});
