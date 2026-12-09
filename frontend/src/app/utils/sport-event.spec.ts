import { sportEvent } from '../components/sport-event/sport-event.testing';
import { describeAttendance, describeAudience, formatEventDate } from './sport-event';

describe('sport-event utils', () => {
  it('formats the date with the end of the event', () => {
    const start = new Date(2026, 9, 3, 15, 0);
    expect(formatEventDate({ startsAt: start.toISOString(), endsAt: null })).toBe(
      'Sábado, 3 de octubre · 15:00',
    );
    expect(
      formatEventDate({
        startsAt: start.toISOString(),
        endsAt: new Date(2026, 9, 3, 19, 0).toISOString(),
      }),
    ).toBe('Sábado, 3 de octubre · 15:00 a 19:00');
    expect(
      formatEventDate(
        { startsAt: start.toISOString(), endsAt: new Date(2026, 9, 4, 13, 0).toISOString() },
        true,
      ),
    ).toBe('Sáb 3/10 · 15:00 hasta el Dom 4/10 · 13:00');
  });

  it('describes the audience', () => {
    expect(describeAudience({ categories: [] })).toBe('Todo el deporte');
    expect(
      describeAudience({
        categories: [
          { id: 'c1', name: 'Sub 14' },
          { id: 'c2', name: 'Primera' },
        ],
      }),
    ).toBe('Sub 14, Primera');
  });

  it('describes the attendance, counting no answer as not going', () => {
    expect(
      describeAttendance(
        sportEvent({ invitedCount: 12, goingCount: 5, notGoingCount: 7, noResponseCount: 4 }),
      ),
    ).toBe('12 invitados · 5 van · 7 no van (4 sin responder)');
    expect(
      describeAttendance(
        sportEvent({ invitedCount: 1, goingCount: 1, notGoingCount: 0, noResponseCount: 0 }),
      ),
    ).toBe('1 invitado · 1 va · 0 no van');
  });
});
