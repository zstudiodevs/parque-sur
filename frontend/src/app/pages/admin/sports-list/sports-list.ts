import { Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { Router, RouterLink } from '@angular/router';
import { SportsService } from '../../../services/sports.service';
import { Sport } from '../../../types/sport.type';
import { toApiErrorMessage } from '../../../utils/api-errors';
import { formatMoney } from '../../../utils/money';
import { SportDialog, SportDialogData } from '../dialogs/sport-dialog';

/** Administración: listado de deportes con su arancel vigente. */
@Component({
  selector: 'app-sports-list',
  imports: [
    RouterLink,
    MatButtonModule,
    MatIconModule,
    MatProgressSpinnerModule,
    MatSlideToggleModule,
  ],
  templateUrl: './sports-list.html',
  styleUrls: ['../../page.scss', './sports-list.scss'],
})
export class SportsList {
  private readonly sportsService = inject(SportsService);
  private readonly dialog = inject(MatDialog);
  private readonly router = inject(Router);

  protected readonly formatMoney = formatMoney;
  protected readonly showInactive = signal(false);

  protected readonly sports = rxResource({
    params: () => ({ includeInactive: this.showInactive() }),
    stream: ({ params }) => this.sportsService.getSports(params.includeInactive),
  });

  protected readonly list = computed(() => (this.sports.hasValue() ? this.sports.value() : []));
  protected readonly errorMessage = computed(() => {
    const error = this.sports.error();
    return error ? toApiErrorMessage(error) : null;
  });

  protected activeCategories(sport: Sport): number {
    return sport.categories.filter((c) => c.isActive).length;
  }

  protected createSport(): void {
    this.dialog
      .open<SportDialog, SportDialogData, Sport>(SportDialog, { data: {} })
      .afterClosed()
      .subscribe((sport) => {
        if (sport) void this.router.navigate(['/admin/sports', sport.id]);
      });
  }
}
