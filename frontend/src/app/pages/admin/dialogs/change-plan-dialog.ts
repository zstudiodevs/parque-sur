import { Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { form, FormField, FormSubmitOptions, required, submit } from '@angular/forms/signals';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { firstValueFrom } from 'rxjs';
import { MembershipsService } from '../../../services/memberships.service';
import { PlansService } from '../../../services/plans.service';
import { Membership } from '../../../types/membership.type';
import { toApiErrorMessage } from '../../../utils/api-errors';
import { describePlan, planOption } from '../../../utils/membership';

export interface ChangePlanDialogData {
  membership: Membership;
}

/**
 * Cambia el plan de una afiliación activa o suspendida, p. ej. a uno bonificado que no se ofrece al público. Ofrece
 * los planes activos salvo el actual. Se cierra con la afiliación actualizada.
 */
@Component({
  selector: 'app-change-plan-dialog',
  imports: [
    FormField,
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatIconModule,
    MatProgressSpinnerModule,
    MatSelectModule,
  ],
  template: `
    <h2 mat-dialog-title>Cambiar plan</h2>
    <form (submit)="onSubmit($event)" novalidate>
      <mat-dialog-content>
        @if (error(); as message) {
          <div class="alert" role="alert" animate.enter="enter-collapse">
            <mat-icon>error</mat-icon>
            <span>{{ message }}</span>
          </div>
        }
        <p class="group-label">
          La cuota nueva se cobra desde la próxima que se genere. Las cuotas ya emitidas no cambian:
          para corregirlas, anúlalas y vuelve a generarlas.
        </p>
        <mat-form-field appearance="outline">
          <mat-label>Plan nuevo</mat-label>
          <mat-select aria-label="Plan nuevo" [formField]="changeForm.planId">
            @for (plan of otherPlans(); track plan.id) {
              <mat-option [value]="plan.id">{{ planOption(plan) }}</mat-option>
            }
          </mat-select>
          <mat-hint>El actual es {{ currentPlan }}</mat-hint>
          <mat-error>{{ changeForm.planId().errors()[0]?.message }}</mat-error>
        </mat-form-field>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close [disabled]="submitting()">
          Cancelar
        </button>
        <button mat-flat-button type="submit" [disabled]="submitting()">
          @if (submitting()) {
            <mat-progress-spinner mode="indeterminate" diameter="18" strokeWidth="2" />
          }
          Cambiar
        </button>
      </mat-dialog-actions>
    </form>
  `,
  styleUrl: '../../../components/dialog-form.scss',
})
export class ChangePlanDialog {
  protected readonly data = inject<ChangePlanDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<ChangePlanDialog, Membership>>(MatDialogRef);
  private readonly membershipsService = inject(MembershipsService);
  private readonly plansService = inject(PlansService);

  protected readonly planOption = planOption;
  protected readonly currentPlan = describePlan(this.data.membership.plan);

  private readonly plans = rxResource({ stream: () => this.plansService.getPlans(true) });
  protected readonly otherPlans = computed(() =>
    this.plans.hasValue()
      ? this.plans.value().filter((p) => p.isActive && p.id !== this.data.membership.plan.id)
      : [],
  );

  protected readonly error = signal<string | null>(null);
  protected readonly model = signal({ planId: '' });
  protected readonly changeForm = form(this.model, (path) => {
    required(path.planId, { message: 'Elige un plan' });
  });
  protected readonly submitting = computed(() => this.changeForm().submitting());

  private readonly submission: FormSubmitOptions<unknown, { planId: string }> = {
    action: async () => {
      this.error.set(null);
      try {
        const changed = await firstValueFrom(
          this.membershipsService.changePlan(this.data.membership.id, this.model().planId),
        );
        this.dialogRef.close(changed);
      } catch (error) {
        this.error.set(toApiErrorMessage(error));
      }
      return undefined;
    },
  };

  protected onSubmit(event: Event): void {
    event.preventDefault();
    void submit(this.changeForm, this.submission);
  }
}
