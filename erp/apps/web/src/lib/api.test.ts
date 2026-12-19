import { describe, expect, it } from 'vitest';
import { money, number, shortDate } from './api';

describe('display formatters', () => {
  it('formats euros and inventory quantities', () => {
    expect(money(1234.5)).toContain('1234,50');
    expect(money(1234.5)).toContain('€');
    expect(number(12.3456)).toContain('12,346');
  });
  it('renders an empty date safely', () => expect(shortDate(null)).toBe('—'));
});
