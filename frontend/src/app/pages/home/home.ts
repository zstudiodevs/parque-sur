import { Component, inject } from '@angular/core';
import { AuthStore } from '../../stores/auth.store';

/** Pantalla de inicio provisional tras iniciar sesión. */
@Component({
  selector: 'app-home',
  template: `
    <section class="hero">
      <p class="eyebrow reveal" style="--i: 0">Inicio</p>
      <h1 class="reveal" style="--i: 1">Hola, {{ store.user()?.firstName ?? '' }}</h1>
      <p class="lead reveal" style="--i: 2">
        Tu sesión está iniciada. Pronto verás aquí todo lo que puedes hacer en Parque Sur.
      </p>
    </section>
  `,
  styles: `
    .hero {
      padding-block: var(--space-6);
    }

    .eyebrow {
      margin: 0 0 var(--space-2);
      color: var(--mat-sys-primary);
      font-weight: 600;
      font-size: 0.8125rem;
      letter-spacing: 0.08em;
      text-transform: uppercase;
    }

    h1 {
      margin: 0;
      font-size: clamp(2rem, 6vw, 3rem);
      font-weight: 700;
      letter-spacing: -0.03em;
      line-height: 1.1;
    }

    .lead {
      margin: var(--space-4) 0 0;
      max-width: 48ch;
      color: var(--mat-sys-on-surface-variant);
      font-size: 1.0625rem;
      line-height: 1.6;
    }
  `,
})
export class Home {
  protected readonly store = inject(AuthStore);
}
