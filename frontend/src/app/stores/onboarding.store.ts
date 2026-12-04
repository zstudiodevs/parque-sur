import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { catchError, of, throwError } from 'rxjs';
import { MembershipsService } from '../services/memberships.service';
import { Membership } from '../types/membership.type';
import { onboardingStep } from '../utils/onboarding';
import { AuthStore } from './auth.store';
import { NotificationsStore } from './notifications.store';

/** Afiliaciones en las que el usuario eligió "Ahora no" a inscribirse a un deporte (por navegador). */
export const ENROLL_DISMISSED_KEY = 'parquesur.onboarding.enrollDismissed';

/**
 * Recorrido del socio: registrarse → solicitar la afiliación → inscribirse a un deporte. Carga la afiliación propia
 * (`GET /api/Memberships/me`; 404 = nunca tuvo) mientras haya sesión y la recarga con cada aviso nuevo (p. ej. al
 * aprobarse). La usan el inicio (tarjeta de próximos pasos), la navegación (punto en "Mi afiliación") y "Mi
 * afiliación", que le pasa cada cambio con `set`. Si la consulta falla, `step` es `null` y no se muestra nada.
 */
@Injectable({ providedIn: 'root' })
export class OnboardingStore {
  private readonly authStore = inject(AuthStore);
  private readonly membershipsService = inject(MembershipsService);
  private readonly notifications = inject(NotificationsStore);

  private readonly resource = rxResource<
    Membership | null,
    { userId: string; received?: string } | undefined
  >({
    params: () => {
      const userId = this.authStore.user()?.id;
      return userId ? { userId, received: this.notifications.lastReceived()?.id } : undefined;
    },
    stream: () =>
      this.membershipsService
        .getMine()
        .pipe(
          catchError((error: unknown) =>
            error instanceof HttpErrorResponse && error.status === HttpStatusCode.NotFound
              ? of(null)
              : throwError(() => error),
          ),
        ),
  });

  /** La afiliación del usuario (`null` si nunca tuvo), o `undefined` mientras carga o si falló. */
  readonly membership = computed(() =>
    this.resource.hasValue() ? this.resource.value() : undefined,
  );
  /** Próximo paso, o `null` si todavía no se sabe. */
  readonly step = computed(() => {
    const membership = this.membership();
    return membership === undefined
      ? null
      : onboardingStep(membership, this.authStore.user()?.id ?? null);
  });

  private readonly dismissed = signal<readonly string[]>(readDismissed());
  /** Eligió "Ahora no" a inscribirse con esta afiliación. */
  readonly enrollDismissed = computed(() => {
    const membership = this.membership();
    return !!membership && this.dismissed().includes(membership.id);
  });
  /** Hay un paso pendiente que conviene destacar en la navegación. */
  readonly needsAttention = computed(() => {
    const step = this.step();
    return step === 'request' || (step === 'enroll' && !this.enrollDismissed());
  });

  /** La afiliación cambió en otra pantalla (solicitud, inscripción, baja…). */
  set(membership: Membership | null): void {
    this.resource.set(membership);
  }

  dismissEnroll(): void {
    const membership = this.membership();
    if (!membership || this.dismissed().includes(membership.id)) return;
    const ids = [...this.dismissed(), membership.id];
    this.dismissed.set(ids);
    try {
      localStorage.setItem(ENROLL_DISMISSED_KEY, JSON.stringify(ids));
    } catch {
      // Sin almacenamiento (modo privado…): se recuerda solo mientras dure la pestaña
    }
  }
}

function readDismissed(): string[] {
  try {
    const value: unknown = JSON.parse(localStorage.getItem(ENROLL_DISMISSED_KEY) ?? '[]');
    return Array.isArray(value) ? value.filter((id): id is string => typeof id === 'string') : [];
  } catch {
    return [];
  }
}
