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
import { describePlan, isLivingMember } from '../../../utils/membership';
import { formatMoney } from '../../../utils/money';

export interface ApproveMembershipDialogData {
  membership: Membership;
}

/**
 * Aprueba una solicitud (y sus miembros pendientes). Permite aprobarla con otro plan, p. ej. uno bonificado
 * que no se ofrece al público. Se cierra con la afiliación aprobada.
 */
@Component({
  selector: 'app-approve-membership-dialog',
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
    <h2 mat-dialog-title>Aprobar afiliación</h2>
    <form (submit)="onSubmit($event)" novalidate>
      <mat-dialog-content>
        @if (error(); as message) {
          <div class="alert" role="alert" animate.enter="enter-collapse">
            <mat-icon>error</mat-icon>
            <span>{{ message }}</span>
          </div>
        }
        <p class="group-label">
          Se aprobará junto con {{ memberCount }} {{ memberCount === 1 ? 'miembro' : 'miembros' }} y
          se asignarán los números de socio.
        </p>
        <mat-form-field appearance="outline">
          <mat-label>Plan</mat-label>
          <mat-select aria-label="Plan" [formField]="approveForm.planId">
            @for (plan of activePlans(); track plan.id) {
              <mat-option [value]="plan.id">
                {{ describePlan(plan) }}
                @if (plan.currentFee; as fee) {
                  · {{ formatMoney(fee.amount) }}
                }
              </mat-option>
            }
          </mat-select>
          <mat-hint>El solicitado es {{ data.membership.plan.name }}</mat-hint>
          <mat-error>{{ approveForm.planId().errors()[0]?.message }}</mat-error>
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
          Aprobar
        </button>
      </mat-dialog-actions>
    </form>
  `,
  styleUrl: '../../../components/dialog-form.scss',
})
export class ApproveMembershipDialog {
  protected readonly data = inject<ApproveMembershipDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef =
    inject<MatDialogRef<ApproveMembershipDialog, Membership>>(MatDialogRef);
  private readonly membershipsService = inject(MembershipsService);
  private readonly plansService = inject(PlansService);

  protected readonly formatMoney = formatMoney;
  protected readonly describePlan = describePlan;
  protected readonly memberCount = this.data.membership.members.filter((m) =>
    isLivingMember(m.status),
  ).length;

  private readonly plans = rxResource({ stream: () => this.plansService.getPlans(true) });
  protected readonly activePlans = computed(() =>
    this.plans.hasValue() ? this.plans.value().filter((p) => p.isActive) : [],
  );

  protected readonly error = signal<string | null>(null);
  protected readonly model = signal({ planId: this.data.membership.plan.id });
  protected readonly approveForm = form(this.model, (path) => {
    required(path.planId, { message: 'Elige un plan' });
  });
  protected readonly submitting = computed(() => this.approveForm().submitting());

  private readonly submission: FormSubmitOptions<unknown, { planId: string }> = {
    action: async () => {
      this.error.set(null);
      const { membership } = this.data;
      const planId = this.model().planId;
      try {
        const approved = await firstValueFrom(
          this.membershipsService.approve(
            membership.id,
            planId === membership.plan.id ? null : planId,
          ),
        );
        this.dialogRef.close(approved);
      } catch (error) {
        this.error.set(toApiErrorMessage(error));
      }
      return undefined;
    },
  };

  protected onSubmit(event: Event): void {
    event.preventDefault();
    void submit(this.approveForm, this.submission);
  }
}
