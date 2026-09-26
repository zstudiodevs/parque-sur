import { Component, input } from '@angular/core';

/**
 * Escudo del Club Parque Sur sobre una placa blanca.
 *
 * El SVG (public/LOGO-PARQUE.svg) es un único trazado negro cuyas zonas "blancas" son huecos
 * transparentes: se pinta con mask-image (color de marca configurable) y la placa blanca rellena
 * los huecos, así se ve igual sobre fondos claros, oscuros o de color.
 */
@Component({
  selector: 'app-club-logo',
  template: `<span class="mark" [class.black]="tone() === 'black'"></span>`,
  host: {
    role: 'img',
    'aria-label': 'Club Parque Sur',
    '[style.--logo-size.px]': 'size()',
  },
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      flex: none;
      box-sizing: border-box;
      width: var(--logo-size);
      height: var(--logo-size);
      /* Un padding en % se calcula sobre el ancho del padre: se deriva del tamaño de la placa. */
      padding: calc(var(--logo-size) * 0.1);
      border-radius: 28%;
      background: #fff;
      box-shadow:
        0 1px 2px rgb(0 0 0 / 0.08),
        0 4px 12px -4px rgb(0 0 0 / 0.18);
    }

    .mark {
      flex: none;
      width: 100%;
      aspect-ratio: 1160 / 1095;
      background-color: var(--club-blue);
      mask: url('/LOGO-PARQUE.svg') center / contain no-repeat;
    }

    .mark.black {
      background-color: var(--club-black);
    }
  `,
})
export class ClubLogo {
  /** Lado de la placa en px. */
  readonly size = input(40);
  /** Color del escudo: azul del club (por defecto) o negro. */
  readonly tone = input<'blue' | 'black'>('blue');
}
