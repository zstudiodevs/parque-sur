import { Component, computed, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';
import { RouterLink } from '@angular/router';
import { filter, Observable, switchMap } from 'rxjs';
import { confirm } from '../../../components/confirm-dialog/confirm-dialog';
import { PlansService } from '../../../services/plans.service';
import { Fee } from '../../../types/fee.type';
import { Plan } from '../../../types/membership.type';
import { toApiErrorMessage } from '../../../utils/api-errors';
import { formatIsoDate } from '../../../utils/dates';
import { PLAN_KIND_LABELS } from '../../../utils/membership';
import { formatMoney } from '../../../utils/money';
import { FeeDialog, FeeDialogData } from '../dialogs/fee-dialog';
import { PlanDialog, PlanDialogData } from '../dialogs/plan-dialog';
import { FeeSection } from '../fee-section/fee-section';

/** Administración de un plan: datos, estado y cuotas. */
@Component({
  selector: 'app-plan-detail',
  imports: [RouterLink, FeeSection, MatButtonModule, MatIconModule, MatProgressSpinnerModule],
  templateUrl: './plan-detail.html',
  styleUrls: ['../../page.scss', '../sport-detail/sport-detail.scss'],
})
export class PlanDetail {
  private readonly plansService = inject(PlansService);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);

  /** Parámetro de ruta `:id` (withComponentInputBinding). */
  readonly id = input.required<string>();

  protected readonly planKindLabels = PLAN_KIND_LABELS;

  protected readonly plan = rxResource({
    params: () => this.id(),
    stream: ({ params }) => this.plansService.getPlan(params),
  });
  protected readonly fees = rxResource({
    params: () => this.id(),
    stream: ({ params }) => this.plansService.getFees(params),
  });

  protected readonly errorMessage = computed(() => {
    const error = this.plan.error();
    return error ? toApiErrorMessage(error) : null;
  });

  protected editPlan(plan: Plan): void {
    this.dialog
      .open<PlanDialog, PlanDialogData, Plan>(PlanDialog, { data: { plan } })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) this.plan.set(saved);
      });
  }

  protected togglePlan(plan: Plan): void {
    const activate = !plan.isActive;
    const request = () => this.plansService.setPlanActive(plan.id, activate);
    const confirmed$ = activate
      ? request()
      : confirm(this.dialog, {
          title: `¿Desactivar ${plan.name}?`,
          message: 'Dejará de ofrecerse para nuevas afiliaciones. Las que ya lo usan no cambian.',
          confirmLabel: 'Desactivar',
          danger: true,
        }).pipe(filter(Boolean), switchMap(request));

    this.run(confirmed$, activate ? 'Plan activado' : 'Plan desactivado', (saved) =>
      this.plan.set(saved),
    );
  }

  protected addFee(plan: Plan): void {
    const latest = this.fees.hasValue() ? this.fees.value()[0] : undefined;
    this.dialog
      .open<FeeDialog, FeeDialogData, Fee>(FeeDialog, {
        data: {
          title: 'Nueva cuota',
          amountHint: 'Cuota social mensual de cada afiliación con este plan',
          latestValidFrom: latest?.validFrom,
          save: (request) => this.plansService.addFee(plan.id, request),
        },
      })
      .afterClosed()
      .subscribe((fee) => {
        if (!fee) return;
        this.reloadFees();
        this.snackBar.open('Cuota creada', undefined, { duration: 3000 });
      });
  }

  protected removeFee(plan: Plan, fee: Fee): void {
    const removed$ = confirm(this.dialog, {
      title: '¿Quitar la cuota programada?',
      message: `Se quitará la cuota de ${formatMoney(fee.amount)} que iba a regir desde el ${formatIsoDate(fee.validFrom)}.`,
      confirmLabel: 'Quitar',
      danger: true,
    }).pipe(
      filter(Boolean),
      switchMap(() => this.plansService.removeFee(plan.id, fee.id)),
    );
    this.run(removed$, 'Cuota quitada', () => this.reloadFees());
  }

  /** Las cuotas cambian también la vigente que muestra el plan. */
  private reloadFees(): void {
    this.fees.reload();
    this.plan.reload();
  }

  private run<T>(
    action$: Observable<T>,
    successMessage: string,
    onSuccess: (value: T) => void,
  ): void {
    action$.subscribe({
      next: (value) => {
        onSuccess(value);
        this.snackBar.open(successMessage, undefined, { duration: 3000 });
      },
      error: (error) => this.snackBar.open(toApiErrorMessage(error), 'Cerrar', { duration: 6000 }),
    });
  }
}
