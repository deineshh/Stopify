import { TimeAgoPipe } from './time-ago.pipe';

describe('TimeAgoPipe', () => {
  it('says how long ago something was', () => {
    const now = Date.parse('2026-12-25T12:00:00Z');
    const ago = (time: string) => new TimeAgoPipe().transform(Date.parse(time), now);
    expect(ago('2026-12-25T11:59:30Z')).toBe('now');
    // A device's clock may be behind the server's.
    expect(ago('2026-12-25T12:01:00Z')).toBe('now');
    expect(ago('2026-12-25T11:58:59Z')).toBe('1 min');
    expect(ago('2026-12-25T11:00:01Z')).toBe('59 min');
    expect(ago('2026-12-25T09:00:00Z')).toBe('3 hr');
    expect(ago('2026-12-24T12:00:00Z')).toBe('1 day');
    expect(ago('2026-12-19T12:00:00Z')).toBe('6 days');
    expect(ago('2026-12-11T12:00:00Z')).toBe('2 weeks');
  });
});
