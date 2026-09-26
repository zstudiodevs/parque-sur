import { TestBed } from '@angular/core/testing';
import { DateAdapter, MAT_DATE_FORMATS } from '@angular/material/core';
import { provideSpanishDates, toIsoDate } from './dates';

describe('dates', () => {
  let adapter: DateAdapter<Date>;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideSpanishDates()] });
    adapter = TestBed.inject(DateAdapter);
  });

  it('parses dd/mm/yyyy', () => {
    const date = adapter.parse('18/04/1992', null)!;
    expect([date.getFullYear(), date.getMonth(), date.getDate()]).toEqual([1992, 3, 18]);
    expect(adapter.parse('5-1-2001', null)!.getDate()).toBe(5);
  });

  it('marks impossible or malformed dates as invalid', () => {
    expect(adapter.isValid(adapter.parse('31/02/1990', null)!)).toBe(false);
    expect(adapter.isValid(adapter.parse('1990-04-18x', null)!)).toBe(false);
    expect(adapter.parse('', null)).toBeNull();
  });

  it('formats as dd/mm/yyyy', () => {
    const formats = TestBed.inject(MAT_DATE_FORMATS);
    expect(adapter.format(new Date(1992, 3, 8), formats.display.dateInput)).toBe('08/04/1992');
  });

  it('serializes to yyyy-MM-dd for the API', () => {
    expect(toIsoDate(new Date(1992, 3, 8))).toBe('1992-04-08');
  });
});
