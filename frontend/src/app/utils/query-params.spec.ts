import { isTrue, oneOf } from './query-params';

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
});
