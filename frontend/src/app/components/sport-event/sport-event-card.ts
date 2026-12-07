import { Component, computed, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { CallupResponse } from '../../types/match.type';
import { SportEvent } from '../../types/sport-event.type';
import { CALLUP_RESPONSES } from '../../utils/match';
import { describeAttendance, describeAudience, formatEventDate } from '../../utils/sport-event';

export interface SportEventAnswer {
  event: SportEvent;
  memberId: string;
  response: Exclude<CallupResponse, 'Pending'>;
}

/**
 * Tarjeta de un evento del deporte: fecha, nombre, a quién va dirigido y lugar. Debajo, los invitados por los que el
 * usuario puede contestar ("Va" / "No va", opcional) y, si lo gestiona, el resumen de asistencia. Enlaza al detalle.
 */
@Component({
  selector: 'app-sport-event-card',
  imports: [MatButtonModule, MatIconModule, RouterLink],
  template: `
    @let e = event();
    <article class="card surface" [class.cancelled]="e.status === 'Cancelled'">
      <a class="main" [routerLink]="['/events', e.id]">
        <span class="when">
          <mat-icon aria-hidden="true">celebration</mat-icon>
          {{ when() }}
        </span>
        <span class="title">{{ e.title }}</span>
        <span class="muted meta">
          <span>{{ e.sportName }} · {{ audience() }}</span>
          @if (e.location) {
            <span>{{ e.location }}</span>
          }
        </span>
        @if (e.status === 'Cancelled') {
          <span class="badge negative">Suspendido</span>
        }
      </a>

      @if (e.canManage) {
        <p class="summary muted">{{ attendance() }}</p>
      }

      @for (a of mine(); track a.memberId) {
        <div class="answer">
          <span class="who">
            {{ a.firstName }} {{ a.lastName }}
            <span class="badge" [class]="responses[a.response].tone">{{
              responses[a.response].label
            }}</span>
          </span>
          @if (a.canRespond) {
            <span class="actions">
              <button
                mat-stroked-button
                type="button"
                [class.chosen]="a.response === 'Confirmed'"
                [disabled]="busy() || a.response === 'Confirmed'"
                (click)="respond.emit({ event: e, memberId: a.memberId, response: 'Confirmed' })"
              >
                <mat-icon>check</mat-icon>
                Va
              </button>
              <button
                mat-stroked-button
                type="button"
                [class.chosen]="a.response === 'Declined'"
                [disabled]="busy() || a.response === 'Declined'"
                (click)="respond.emit({ event: e, memberId: a.memberId, response: 'Declined' })"
              >
                <mat-icon>close</mat-icon>
                No va
              </button>
            </span>
          }
        </div>
      }
    </article>
  `,
  styleUrls: ['../../pages/page.scss', '../match/match-card.scss'],
})
export class SportEventCard {
  readonly event = input.required<SportEvent>();
  /** Mientras se guarda una respuesta. */
  readonly busy = input(false);
  readonly respond = output<SportEventAnswer>();

  protected readonly responses = CALLUP_RESPONSES;
  protected readonly when = computed(() => formatEventDate(this.event(), true));
  protected readonly audience = computed(() => describeAudience(this.event()));
  protected readonly attendance = computed(() => describeAttendance(this.event()));
  /** Los invitados por los que responde el usuario (él o su grupo). */
  protected readonly mine = computed(() => this.event().attendees.filter((a) => a.isMine));
}
