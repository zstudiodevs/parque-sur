import { Component, computed, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { OnboardingStep } from '../../utils/onboarding';

/** Pasos en los que el inicio muestra la tarjeta. */
export type GuidedStep = Extract<OnboardingStep, 'request' | 'pending' | 'enroll'>;

export function isGuidedStep(step: OnboardingStep | null): step is GuidedStep {
  return step === 'request' || step === 'pending' || step === 'enroll';
}

/**
 * Próximo paso del recorrido del socio en el inicio: crear la cuenta (hecho) → hacerse socio → elegir un deporte,
 * con un único botón hacia "Mi afiliación". En `enroll`, "Ahora no" la descarta (`dismiss`).
 */
@Component({
  selector: 'app-onboarding-card',
  imports: [MatButtonModule, MatIconModule, RouterLink],
  template: `
    <section class="onboarding surface" aria-labelledby="onboarding-title">
      <ol class="steps" aria-label="Tus pasos para hacerte socio">
        <li class="done">
          <span class="dot" aria-hidden="true"><mat-icon>check</mat-icon></span>
          <span class="step-label"
            >Crear tu cuenta<span class="visually-hidden"> (hecho)</span></span
          >
        </li>
        <li
          [class.done]="stage() > 1"
          [class.current]="stage() === 1"
          [attr.aria-current]="stage() === 1 ? 'step' : null"
        >
          <span class="dot" aria-hidden="true">
            @if (stage() > 1) {
              <mat-icon>check</mat-icon>
            } @else if (step() === 'pending') {
              <mat-icon>hourglass_top</mat-icon>
            } @else {
              2
            }
          </span>
          <span class="step-label"
            >Hacerte socio
            @if (stage() > 1) {
              <span class="visually-hidden"> (hecho)</span>
            }
          </span>
        </li>
        <li [class.current]="stage() === 2" [attr.aria-current]="stage() === 2 ? 'step' : null">
          <span class="dot" aria-hidden="true">3</span>
          <span class="step-label">Elegir tu deporte</span>
        </li>
      </ol>

      <div class="body">
        @switch (step()) {
          @case ('request') {
            <h2 id="onboarding-title">Hazte socio de Parque Sur</h2>
            <p>
              Para entrenar y jugar en el club tienes que ser socio. Elige un plan y el club
              revisará tu solicitud.
            </p>
            @if (sportNames().length) {
              <p class="muted">Deportes del club: {{ sportNames().join(', ') }}.</p>
            }
            <div class="actions">
              <a mat-flat-button routerLink="/membership">
                <mat-icon>badge</mat-icon>
                Ver planes
              </a>
            </div>
          }
          @case ('pending') {
            <h2 id="onboarding-title">Tu solicitud está en revisión</h2>
            <p>
              Te avisaremos por aquí cuando el club la apruebe. Después podrás inscribirte a un
              deporte.
            </p>
            @if (isFamily()) {
              <p class="muted">Mientras tanto, puedes sumar a tu grupo familiar.</p>
            }
            <div class="actions">
              <a mat-stroked-button routerLink="/membership">Ver mi solicitud</a>
            </div>
          }
          @case ('enroll') {
            <h2 id="onboarding-title">¡Ya eres socio! Elige tu deporte</h2>
            <p>
              Mira los deportes y las categorías del club e inscríbete. El club confirmará tu lugar.
            </p>
            <div class="actions">
              <a mat-flat-button routerLink="/membership" [queryParams]="{ inscribir: 'true' }">
                <mat-icon>sports</mat-icon>
                Ver deportes
              </a>
              <button mat-button type="button" (click)="dismiss.emit()">Ahora no</button>
            </div>
          }
        }
      </div>
    </section>
  `,
  styleUrls: ['../../pages/page.scss', './onboarding-card.scss'],
})
export class OnboardingCard {
  readonly step = input.required<GuidedStep>();
  /** Nombres de los deportes del club, para contar qué se puede practicar antes de afiliarse. */
  readonly sportNames = input<readonly string[]>([]);
  /** La afiliación pendiente es de un grupo familiar (se puede ir sumando gente). */
  readonly isFamily = input(false);
  readonly dismiss = output<void>();

  /** Paso actual (0 = crear la cuenta, siempre hecho). */
  protected readonly stage = computed(() => (this.step() === 'enroll' ? 2 : 1));
}
