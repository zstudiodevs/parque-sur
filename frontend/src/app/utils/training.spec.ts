import { TrainingSlot } from '../types/training.type';
import {
  apiTime,
  describeSlot,
  formatTrainingDay,
  shortTime,
  upcomingOccurrences,
} from './training';

const slot = (overrides: Partial<TrainingSlot> = {}): TrainingSlot => ({
  id: 's1',
  sportId: 'sp1',
  sportName: 'Hockey',
  categoryId: 'c1',
  categoryName: 'Sub 14',
  categoryGender: 'Female',
  dayOfWeek: 'Tuesday',
  startTime: '18:00:00',
  endTime: '19:30:00',
  location: 'Cancha 2',
  cancellations: [],
  ...overrides,
});

describe('training utils', () => {
  it('formats times and the schedule', () => {
    expect(shortTime('18:00:00')).toBe('18:00');
    expect(apiTime('18:00')).toBe('18:00:00');
    expect(apiTime('18:00:00')).toBe('18:00:00');
    expect(describeSlot(slot())).toBe('Martes de 18:00 a 19:30');
  });

  it('formats a training day', () => {
    expect(formatTrainingDay('2026-09-29')).toBe('Martes 29/9');
    expect(formatTrainingDay('2026-10-04')).toBe('Domingo 4/10');
  });

  it('lists the upcoming days of each slot, by date and time', () => {
    // Domingo 27/09/2026
    const from = new Date(2026, 8, 27, 20, 0);
    const tuesday = slot();
    const monday = slot({ id: 's2', dayOfWeek: 'Monday', startTime: '17:00:00' });
    const lateTuesday = slot({
      id: 's3',
      startTime: '20:00:00',
      cancellations: [{ date: '2026-09-29', reason: 'Lluvia' }],
    });

    const days = upcomingOccurrences([tuesday, lateTuesday, monday], 9, from);

    expect(days.map((d) => `${d.date} ${d.slot.id} ${d.isCancelled}`)).toEqual([
      '2026-09-28 s2 false',
      '2026-09-29 s1 false',
      '2026-09-29 s3 true',
      '2026-10-05 s2 false',
    ]);
    expect(days[2].cancelReason).toBe('Lluvia');
  });

  it('includes today', () => {
    const sunday = new Date(2026, 8, 27, 9, 0);
    expect(
      upcomingOccurrences([slot({ dayOfWeek: 'Sunday' })], 1, sunday).map((d) => d.date),
    ).toEqual(['2026-09-27']);
  });
});
