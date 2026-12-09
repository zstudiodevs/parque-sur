import { DestroyRef, Directive, ElementRef, inject } from '@angular/core';

/** dd + mm + aaaa. */
export const DATE_MASK_MAX_DIGITS = 8;

/**
 * Arma dd/mm/aaaa con los dígitos del texto (como mucho 8). La barra aparece cuando llega el dígito
 * siguiente (`12` → `12`, `121` → `12/1`), así borrar no pelea con ella.
 */
export function formatDateDigits(value: string): string {
  const digits = value.replace(/\D/g, '').slice(0, DATE_MASK_MAX_DIGITS);
  if (digits.length <= 2) return digits;
  if (digits.length <= 4) return `${digits.slice(0, 2)}/${digits.slice(2)}`;
  return `${digits.slice(0, 2)}/${digits.slice(2, 4)}/${digits.slice(4)}`;
}

/** Posición en el texto formateado justo después de su dígito número `count`. */
function caretAfterDigits(formatted: string, count: number): number {
  if (count <= 0) return 0;
  let seen = 0;
  for (let i = 0; i < formatted.length; i++) {
    if (/\d/.test(formatted[i]) && ++seen === count) return i + 1;
  }
  return formatted.length;
}

const countDigits = (text: string) => text.replace(/\D/g, '').length;

/**
 * Máscara dd/mm/aaaa para los inputs de `mat-datepicker`: solo dígitos, como mucho 8, con las barras
 * puestas mientras se escribe. Escucha `input` en fase de captura para corregir el texto antes de que
 * lo lea el `MatDatepickerInput` (que lo parsea con `DayMonthYearDateAdapter`).
 */
@Directive({
  selector: 'input[appDateMask]',
  host: { inputmode: 'numeric' },
})
export class DateMask {
  private readonly input = inject<ElementRef<HTMLInputElement>>(ElementRef).nativeElement;

  constructor() {
    // El autocompletado del navegador mete textos que no son fechas; el de nacimiento trae `bday`
    if (!this.input.hasAttribute('autocomplete')) this.input.setAttribute('autocomplete', 'off');

    const onBeforeInput = (event: InputEvent) => this.onBeforeInput(event);
    const onInput = () => this.onInput();
    this.input.addEventListener('beforeinput', onBeforeInput);
    this.input.addEventListener('input', onInput, { capture: true });
    inject(DestroyRef).onDestroy(() => {
      this.input.removeEventListener('beforeinput', onBeforeInput);
      this.input.removeEventListener('input', onInput, { capture: true });
    });
  }

  /**
   * Corta lo que se tipea si no trae ningún dígito o si ya están los 8 (pegar y borrar pasan
   * siempre; si llega texto con dígitos y otros caracteres, `input` se queda con los dígitos).
   */
  private onBeforeInput(event: InputEvent): void {
    if (event.inputType !== 'insertText' || event.data === null) return;
    if (!/\d/.test(event.data)) {
      event.preventDefault();
      return;
    }
    const { value, selectionStart, selectionEnd } = this.input;
    const replacing =
      selectionStart !== null && selectionEnd !== null && selectionEnd > selectionStart;
    if (!replacing && countDigits(value) >= DATE_MASK_MAX_DIGITS) event.preventDefault();
  }

  private onInput(): void {
    const raw = this.input.value;
    const formatted = formatDateDigits(raw);
    if (formatted === raw) return;

    // El cursor queda después del mismo dígito que antes (editar en el medio no salta al final)
    const caret = this.input.selectionStart ?? raw.length;
    const digitsBefore = Math.min(countDigits(raw.slice(0, caret)), DATE_MASK_MAX_DIGITS);
    this.input.value = formatted;
    const position = caretAfterDigits(formatted, digitsBefore);
    this.input.setSelectionRange(position, position);
  }
}
