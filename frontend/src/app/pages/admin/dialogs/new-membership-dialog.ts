import { Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import {
  email,
  form,
  FormField,
  FormSubmitOptions,
  required,
  submit,
} from '@angular/forms/signals';
import { MatButtonModule } from '@angular/material/button';
import { MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { firstValueFrom } from 'rxjs';
import { MembershipsService } from '../../../services/memberships.service';
import { PlansService } from '../../../services/plans.service';
import { Membership } from '../../../types/membership.type';
import { toApiErrorMessage } from '../../../utils/api-errors';
import { describePlan } from '../../../utils/membership';
import { formatMoney } from '../../../utils/money';

interface NewMembershipModel {
  email: string;
  planId: string;
}

/** Alta en ventanilla: afiliación para un usuario ya registrado, que nace aprobada. Se cierra con la afiliación creada. */
@Component({
  selector: 'app-new-membership-dialog',
  imports: [
    FormField,
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
    MatSelectModule,
  ],
  template: `
    <h2 mat-dialog-title>Nueva afiliación</h2>
    <form (submit)="onSubmit($event)" novalidate>
      <mat-dialog-content>
        @if (error(); as message) {
          <div class="alert" role="alert" animate.enter="enter-collapse">
            <mat-icon>error</mat-icon>
            <span>{{ message }}</span>
          </div>
        }
        <p class="group-label">
          Queda aprobada al instante. La persona tiene que estar registrada.
        </p>
        <mat-form-field appearance="outline">
          <mat-label>Email del titular</mat-label>
          <input
            matInput
            type="email"
            inputmode="email"
            autocomplete="off"
            autocapitalize="off"
            spellcheck="false"
            [formField]="membershipForm.email"
          />
          <mat-error>{{ membershipForm.email().errors()[0]?.message }}</mat-error>
        </mat-form-field>
        <mat-form-field appearance="outline">
          <mat-label>Plan</mat-label>
          <mat-select aria-label="Plan" [formField]="membershipForm.planId">
            @for (plan of activePlans(); track plan.id) {
              <mat-option [value]="plan.id">
                {{ describePlan(plan) }}
                @if (plan.currentFee; as fee) {
                  · {{ formatMoney(fee.amount) }}
                }
                @if (!plan.isPublic) {
                  (solo personal)
                }
              </mat-option>
            }
          </mat-select>
          <mat-error>{{ membershipForm.planId().errors()[0]?.message }}</mat-error>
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
          Crear y aprobar
        </button>
      </mat-dialog-actions>
    </form>
  `,
  styleUrl: '../../../components/dialog-form.scss',
})
export class NewMembershipDialog {
  private readonly dialogRef = inject<MatDialogRef<NewMembershipDialog, Membership>>(MatDialogRef);
  private readonly membershipsService = inject(MembershipsService);
  private readonly plansService = inject(PlansService);

  protected readonly formatMoney = formatMoney;
  protected readonly describePlan = describePlan;

  private readonly plans = rxResource({ stream: () => this.plansService.getPlans(true) });
  protected readonly activePlans = computed(() =>
    this.plans.hasValue() ? this.plans.value().filter((p) => p.isActive) : [],
  );

  protected readonly error = signal<string | null>(null);
  protected readonly model = signal<NewMembershipModel>({ email: '', planId: '' });
  protected readonly membershipForm = form(this.model, (path) => {
    required(path.email, { message: 'Introduce el email' });
    email(path.email, { message: 'Introduce un email válido' });
    required(path.planId, { message: 'Elige un plan' });
  });
  protected readonly submitting = computed(() => this.membershipForm().submitting());

  private readonly submission: FormSubmitOptions<unknown, NewMembershipModel> = {
    action: async () => {
      this.error.set(null);
      const { email, planId } = this.model();
      try {
        const membership = await firstValueFrom(
          this.membershipsService.create(email.trim(), planId),
        );
        this.dialogRef.close(membership);
      } catch (error) {
        this.error.set(toApiErrorMessage(error));
      }
      return undefined;
    },
  };

  protected onSubmit(event: Event): void {
    event.preventDefault();
    void submit(this.membershipForm, this.submission);
  }
}
