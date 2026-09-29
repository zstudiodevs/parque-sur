import { Component, computed, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { CallupResponse, Match } from '../../types/match.type';
import { CALLUP_RESPONSES, formatMatchDate, formatTime } from '../../utils/match';

export interface CallupAnswer {
  match: Match;
  memberId: string;
  response: Exclude<CallupResponse, 'Pending'>;
}

/**
 * Tarjeta de un partido: fecha, rival, local o visitante, presentación y lugar. Debajo, los citados por los que el
 * usuario puede contestar (con "Voy" / "No voy") y, si lo gestiona, el resumen de respuestas. Enlaza al detalle.
 */
@Component({
  selector: 'app-match-card',
  imports: [MatButtonModule, MatIconModule, RouterLink],
  template: `
    @let m = match();
    <article class="card surface" [class.cancelled]="m.status === 'Cancelled'">
      <a class="main" [routerLink]="['/matches', m.id]">
        <span class="when">
          <mat-icon aria-hidden="true">event</mat-icon>
          {{ when() }}
        </span>
        <span class="title">{{ m.categoryName }} vs {{ m.opponent }}</span>
        <span class="muted meta">
          <span>{{ m.sportName }}</span>
          <span>{{ m.isHome ? 'Local' : 'Visitante' }}</span>
          @if (m.meetAt) {
            <span>Presentación {{ meet() }}</span>
          }
          @if (m.location) {
            <span>{{ m.location }}</span>
          }
        </span>
        @if (m.status === 'Cancelled') {
          <span class="badge negative">Suspendido</span>
        }
      </a>

      @if (m.canManage) {
        <p class="summary muted">
          {{ m.callups.length }} {{ m.callups.length === 1 ? 'citado' : 'citados' }} ·
          {{ m.confirmedCount }} {{ m.confirmedCount === 1 ? 'va' : 'van' }} ·
          {{ m.declinedCount }} no · {{ m.pendingCount }} sin responder
        </p>
      }

      @for (c of mine(); track c.memberId) {
        <div class="answer">
          <span class="who">
            {{ c.firstName }} {{ c.lastName }}
            <span class="badge" [class]="responses[c.response].tone">{{
              responses[c.response].label
            }}</span>
          </span>
          @if (c.canRespond) {
            <span class="actions">
              <button
                mat-stroked-button
                type="button"
                [class.chosen]="c.response === 'Confirmed'"
                [disabled]="busy() || c.response === 'Confirmed'"
                (click)="respond.emit({ match: m, memberId: c.memberId, response: 'Confirmed' })"
              >
                <mat-icon>check</mat-icon>
                Va
              </button>
              <button
                mat-stroked-button
                type="button"
                [class.chosen]="c.response === 'Declined'"
                [disabled]="busy() || c.response === 'Declined'"
                (click)="respond.emit({ match: m, memberId: c.memberId, response: 'Declined' })"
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
  styleUrls: ['../../pages/page.scss', './match-card.scss'],
})
export class MatchCard {
  readonly match = input.required<Match>();
  /** Mientras se guarda una respuesta. */
  readonly busy = input(false);
  readonly respond = output<CallupAnswer>();

  protected readonly responses = CALLUP_RESPONSES;
  protected readonly when = computed(() => formatMatchDate(this.match().startsAt, true));
  protected readonly meet = computed(() => {
    const meetAt = this.match().meetAt;
    return meetAt ? formatTime(meetAt) : '';
  });
  /** Los citados por los que responde el usuario (él o su grupo), aunque el partido ya no admita respuestas. */
  protected readonly mine = computed(() => this.match().callups.filter((c) => c.isMine));
}
