import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { form, FormField } from '@angular/forms/signals';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatInputModule } from '@angular/material/input';
import { DateMask, formatDateDigits } from './date-mask';
import { provideSpanishDates } from './dates';

@Component({
  imports: [DateMask, FormField, MatDatepickerModule, MatInputModule],
  providers: [provideSpanishDates()],
  template: `
    <input matInput [matDatepicker]="picker" appDateMask [formField]="dateForm.date" />
    <mat-datepicker #picker />
  `,
})
class Host {
  readonly model = signal<{ date: Date | null }>({ date: null });
  readonly dateForm = form(this.model);
}

describe('formatDateDigits', () => {
  it('adds the slashes as the digits arrive', () => {
    expect(formatDateDigits('1')).toBe('1');
    expect(formatDateDigits('12')).toBe('12');
    expect(formatDateDigits('121')).toBe('12/1');
    expect(formatDateDigits('1210')).toBe('12/10');
    expect(formatDateDigits('12101')).toBe('12/10/1');
    expect(formatDateDigits('12101234')).toBe('12/10/1234');
  });

  it('keeps 8 digits at most and drops everything else', () => {
    expect(formatDateDigits('121012345678')).toBe('12/10/1234');
    expect(formatDateDigits('12/10/1980')).toBe('12/10/1980');
    expect(formatDateDigits('1a2-1 0.1980x')).toBe('12/10/1980');
    expect(formatDateDigits('')).toBe('');
  });
});

describe('DateMask', () => {
  let host: Host;
  let input: HTMLInputElement;

  beforeEach(async () => {
    const fixture = TestBed.createComponent(Host);
    host = fixture.componentInstance;
    await fixture.whenStable();
    input = fixture.nativeElement.querySelector('input');
  });

  /** Simula lo que deja el navegador en el input tras una edición y dispara el evento. */
  function edit(value: string, caret = value.length): void {
    input.value = value;
    input.setSelectionRange(caret, caret);
    input.dispatchEvent(new Event('input', { bubbles: true }));
  }

  function beforeInput(data: string): InputEvent {
    const event = new InputEvent('beforeinput', {
      inputType: 'insertText',
      data,
      cancelable: true,
    });
    input.dispatchEvent(event);
    return event;
  }

  it('formats what is typed and the datepicker receives the formatted date', () => {
    edit('12101990');

    expect(input.value).toBe('12/10/1990');
    const date = host.model().date!;
    expect([date.getFullYear(), date.getMonth(), date.getDate()]).toEqual([1990, 9, 12]);
  });

  it('accepts a pasted date with or without slashes', () => {
    edit('31/12/2000');
    expect(input.value).toBe('31/12/2000');

    edit('01022003');
    expect(input.value).toBe('01/02/2003');
    expect(host.model().date!.getMonth()).toBe(1);
  });

  it('blocks letters and a ninth digit', () => {
    expect(beforeInput('a').defaultPrevented).toBe(true);
    expect(beforeInput('/').defaultPrevented).toBe(true);
    expect(beforeInput('1').defaultPrevented).toBe(false);
    // Texto con dígitos de una vez (autocompletar): pasa y el formato se queda con los dígitos.
    expect(beforeInput('1a2').defaultPrevented).toBe(false);

    edit('12101990');
    input.setSelectionRange(10, 10);
    expect(beforeInput('5').defaultPrevented).toBe(true);

    // Con texto seleccionado, el dígito lo reemplaza
    input.setSelectionRange(8, 10);
    expect(beforeInput('5').defaultPrevented).toBe(false);
  });

  it('keeps the caret after the same digit when editing in the middle', () => {
    // "12/10/1990" → borra el "0" del mes con el cursor detrás de él
    edit('12/1/1990', 4);

    expect(input.value).toBe('12/11/990');
    expect(input.selectionStart).toBe(4);
  });

  it('is numeric and turns off autocomplete when the input has none', () => {
    expect(input.getAttribute('inputmode')).toBe('numeric');
    expect(input.getAttribute('autocomplete')).toBe('off');
  });
});
