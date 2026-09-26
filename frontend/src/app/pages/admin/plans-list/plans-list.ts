import { Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { Router, RouterLink } from '@angular/router';
import { PlansService } from '../../../services/plans.service';
import { Plan } from '../../../types/membership.type';
import { toApiErrorMessage } from '../../../utils/api-errors';
import { PLAN_KIND_LABELS } from '../../../utils/membership';
import { formatMoney } from '../../../utils/money';
import { PlanDialog, PlanDialogData } from '../dialogs/plan-dialog';

/** Administración: planes de afiliación (tipos de socio) con su cuota vigente. */
@Component({
  selector: 'app-plans-list',
  imports: [RouterLink, MatButtonModule, MatIconModule, MatProgressSpinnerModule],
  templateUrl: './plans-list.html',
  // Mismas tarjetas que el listado de deportes
  styleUrls: ['../../page.scss', '../sports-list/sports-list.scss'],
})
export class PlansList {
  private readonly plansService = inject(PlansService);
  private readonly dialog = inject(MatDialog);
  private readonly router = inject(Router);

  protected readonly formatMoney = formatMoney;
  protected readonly planKindLabels = PLAN_KIND_LABELS;

  protected readonly plans = rxResource({ stream: () => this.plansService.getPlans(true) });
  protected readonly list = computed(() => (this.plans.hasValue() ? this.plans.value() : []));
  protected readonly errorMessage = computed(() => {
    const error = this.plans.error();
    return error ? toApiErrorMessage(error) : null;
  });

  protected createPlan(): void {
    this.dialog
      .open<PlanDialog, PlanDialogData, Plan>(PlanDialog, { data: {} })
      .afterClosed()
      .subscribe((plan) => {
        if (plan) void this.router.navigate(['/admin/plans', plan.id]);
      });
  }
}
