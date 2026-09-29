import { Component, computed, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';
import { firstValueFrom } from 'rxjs';
import { CallupsDialog, CallupsDialogData } from '../../components/match/callups-dialog';
import { MatchDialog, MatchDialogData } from '../../components/match/match-dialog';
import { confirm } from '../../components/confirm-dialog/confirm-dialog';
import { CoachesService } from '../../services/coaches.service';
import { MatchesService } from '../../services/matches.service';
import { CallupResponse, Match } from '../../types/match.type';
import { toApiErrorMessage } from '../../utils/api-errors';
import { CALLUP_RESPONSES, formatMatchDate, formatTime, isOpen } from '../../utils/match';
import { formatRelativeTime } from '../../utils/relative-time';

/**
 * Detalle de un partido: datos, citados con su respuesta y, para quien responde por algún citado, "Va" / "No va". El
 * entrenador de la categoría (o un Admin) lo edita, cambia la citación o lo suspende.
 */
@Component({
  selector: 'app-match-detail',
  imports: [MatButtonModule, MatIconModule, MatProgressSpinnerModule],
  templateUrl: './match-detail.html',
  styleUrls: ['../page.scss', './match-detail.scss'],
})
export class MatchDetail {
  private readonly matchesService = inject(MatchesService);
  private readonly coachesService = inject(CoachesService);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);

  /** De la ruta (`/matches/:matchId`). */
  readonly matchId = input.required<string>();

  protected readonly resource = rxResource({
    params: () => this.matchId(),
    stream: ({ params }) => this.matchesService.get(params),
  });
  protected readonly match = computed(() =>
    this.resource.hasValue() ? this.resource.value() : null,
  );
  protected readonly errorMessage = computed(() =>
    this.resource.error() ? toApiErrorMessage(this.resource.error()) : null,
  );
  protected readonly busy = signal(false);

  protected readonly open = computed(() => {
    const match = this.match();
    return !!match && isOpen(match);
  });
  protected readonly when = computed(() => {
    const match = this.match();
    return match ? formatMatchDate(match.startsAt) : '';
  });
  protected readonly responses = CALLUP_RESPONSES;
  protected readonly time = formatTime;
  protected readonly ago = (iso: string) => formatRelativeTime(iso);

  protected async respond(
    memberId: string,
    response: Exclude<CallupResponse, 'Pending'>,
  ): Promise<void> {
    await this.run(
      () => firstValueFrom(this.matchesService.respond(this.matchId(), memberId, response)),
      response === 'Confirmed' ? 'Asistencia confirmada' : 'Avisaste que no va',
    );
  }

  protected edit(match: Match): void {
    this.dialog
      .open<MatchDialog, MatchDialogData, Match>(MatchDialog, {
        width: '520px',
        data: { match, save: (details) => this.matchesService.update(match.id, details) },
      })
      .afterClosed()
      .subscribe((updated) => {
        if (updated) this.updated(updated, 'Partido actualizado');
      });
  }

  protected async editCallups(match: Match): Promise<void> {
    let players;
    try {
      players = (await firstValueFrom(this.coachesService.getMyRoster(match.categoryId))).players
        .filter((p) => p.status === 'Active')
        .map((p) => ({ memberId: p.memberId, name: `${p.lastName}, ${p.firstName}` }));
    } catch (error) {
      this.snackBar.open(toApiErrorMessage(error), 'Cerrar', { duration: 5000 });
      return;
    }
    // Los citados que ya no juegan en la categoría también aparecen, para poder sacarlos
    for (const c of match.callups) {
      if (!players.some((p) => p.memberId === c.memberId)) {
        players.push({ memberId: c.memberId, name: `${c.lastName}, ${c.firstName}` });
      }
    }

    this.dialog
      .open<CallupsDialog, CallupsDialogData, Match>(CallupsDialog, {
        width: '480px',
        data: {
          players,
          selected: match.callups.map((c) => c.memberId),
          save: (memberIds) => this.matchesService.setCallups(match.id, memberIds),
        },
      })
      .afterClosed()
      .subscribe((updated) => {
        if (updated) this.updated(updated, 'Citación actualizada');
      });
  }

  protected cancel(match: Match): void {
    confirm(this.dialog, {
      title: 'Suspender el partido',
      message: `Se avisará a los ${match.callups.length} citados. El partido queda en el historial como suspendido.`,
      confirmLabel: 'Suspender',
      danger: true,
    }).subscribe((ok) => {
      if (ok)
        void this.run(
          () => firstValueFrom(this.matchesService.cancel(match.id)),
          'Partido suspendido',
        );
    });
  }

  private async run(action: () => Promise<Match>, done: string): Promise<void> {
    this.busy.set(true);
    try {
      this.updated(await action(), done);
    } catch (error) {
      this.snackBar.open(toApiErrorMessage(error), 'Cerrar', { duration: 5000 });
    } finally {
      this.busy.set(false);
    }
  }

  private updated(match: Match, message: string): void {
    this.resource.set(match);
    this.snackBar.open(message, undefined, { duration: 3000 });
  }
}
