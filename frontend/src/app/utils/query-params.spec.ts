import { guidOrNull, isTrue, oneOf } from './query-params';

describe('query param helpers', () => {
  it('accepts only allowed values', () => {
    expect(oneOf('all', ['pending', 'all'] as const)).toBe('all');
    expect(oneOf('other', ['pending', 'all'] as const)).toBeNull();
    expect(oneOf(undefined, ['pending', 'all'] as const)).toBeNull();
  });

  it('reads booleans strictly', () => {
    expect(isTrue('true')).toBe(true);
    expect(isTrue('1')).toBe(false);
    expect(isTrue(undefined)).toBe(false);
  });

  it('accepts only guids as ids', () => {
    expect(guidOrNull('0193A3B4-1C2D-7E8F-9A0B-1C2D3E4F5A6B')).toBe(
      '0193a3b4-1c2d-7e8f-9a0b-1c2d3e4f5a6b',
    );
    expect(guidOrNull('plan-1')).toBeNull();
    expect(guidOrNull('')).toBeNull();
    expect(guidOrNull(undefined)).toBeNull();
  });
});
