import { describeMatch, formatMatchDate, formatTime, isOpen, splitLocal, toUtcIso } from './match';

describe('match utils', () => {
  // Instantes armados en la hora local del navegador de los tests
  const saturday = new Date(2026, 9, 3, 15, 0).toISOString();

  it('formats the date and time in local time', () => {
    expect(formatTime(saturday)).toBe('15:00');
    expect(formatMatchDate(saturday)).toBe('Sábado, 3 de octubre · 15:00');
    expect(formatMatchDate(saturday, true)).toMatch(/^Sáb.* 3\/10 · 15:00$/);
  });

  it('describes the match', () => {
    expect(describeMatch({ categoryName: 'Sub 14', opponent: 'Club Atlético' })).toBe(
      'Sub 14 vs Club Atlético',
    );
  });

  it('composes and splits local date and time', () => {
    const iso = toUtcIso(new Date(2026, 9, 3), '15:30');

    expect(iso).toBe(new Date(2026, 9, 3, 15, 30).toISOString());
    const { day, time } = splitLocal(iso);
    expect([day.getFullYear(), day.getMonth(), day.getDate(), day.getHours(), time]).toEqual([
      2026,
      9,
      3,
      0,
      '15:30',
    ]);
  });

  it('is open while scheduled and not started', () => {
    const now = new Date(2026, 9, 1);
    expect(isOpen({ status: 'Scheduled', startsAt: saturday }, now)).toBe(true);
    expect(isOpen({ status: 'Cancelled', startsAt: saturday }, now)).toBe(false);
    expect(isOpen({ status: 'Scheduled', startsAt: saturday }, new Date(2026, 9, 4))).toBe(false);
  });
});
