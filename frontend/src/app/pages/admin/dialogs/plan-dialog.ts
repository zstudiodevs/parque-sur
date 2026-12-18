import { Component, computed, inject, signal } from '@angular/core';
import {
  disabled,
  form,
  FormField,
  FormSubmitOptions,
  maxLength,
  minLength,
  required,
  submit,
} from '@angular/forms/signals';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { firstValueFrom } from 'rxjs';
import { PlansService } from '../../../services/plans.service';
import { Plan, PlanKind } from '../../../types/membership.type';
import { toApiErrorMessage } from '../../../utils/api-errors';
import { PLAN_KIND_LABELS } from '../../../utils/membership';
import { freeTextRule, labelRule } from '../../../utils/safe-text';
import { MEMBERSHIP_LIMITS as L } from '../../../utils/validation';

export interface PlanDialogData {
  /** Plan a editar; sin él, el diálogo crea uno nuevo. */
  plan?: Plan;
}

interface PlanModel {
  name: string;
  kind: PlanKind | '';
  description: string;
  isPublic: boolean;
  isBonified: boolean;
}

/**
 * Alta o edición de un plan. El tipo solo se elige al crearlo. Un plan bonificado no se ofrece a los socios: al
 * marcarlo se apaga "Se ofrece a los socios". Se cierra con el plan guardado.
 */
@Component({
  selector: 'app-plan-dialog',
  imports: [
    FormField,
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
    MatSelectModule,
    MatSlideToggleModule,
  ],
  templateUrl: './plan-dialog.html',
  styleUrls: ['../../../components/dialog-form.scss', './plan-dialog.scss'],
})
export class PlanDialog {
  protected readonly data = inject<PlanDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<PlanDialog, Plan>>(MatDialogRef);
  private readonly plansService = inject(PlansService);

  protected readonly kindOptions = Object.entries(PLAN_KIND_LABELS) as [PlanKind, string][];
  protected readonly error = signal<string | null>(null);
  protected readonly model = signal<PlanModel>({
    name: this.data.plan?.name ?? '',
    kind: this.data.plan?.kind ?? '',
    description: this.data.plan?.description ?? '',
    isPublic: this.data.plan?.isPublic ?? true,
    isBonified: this.data.plan?.isBonified ?? false,
  });

  protected readonly planForm = form(this.model, (path) => {
    required(path.name, { message: 'Introduce un nombre' });
    minLength(path.name, L.planName.min, { message: `Mínimo ${L.planName.min} caracteres` });
    maxLength(path.name, L.planName.max, { message: `Máximo ${L.planName.max} caracteres` });
    labelRule(path.name);
    required(path.kind, { message: 'Elige el tipo' });
    maxLength(path.description, L.planDescription.max, {
      message: `Máximo ${L.planDescription.max} caracteres`,
    });
    freeTextRule(path.description);
    disabled(path.isPublic, () => this.model().isBonified);
  });

  protected readonly submitting = computed(() => this.planForm().submitting());

  private readonly submission: FormSubmitOptions<unknown, PlanModel> = {
    action: async () => {
      this.error.set(null);
      const { name, kind, description, isPublic, isBonified } = this.model();
      const request = {
        name: name.trim(),
        description: description.trim() || null,
        isPublic: isPublic && !isBonified,
        isBonified,
      };
      const plan = this.data.plan;
      try {
        const saved = await firstValueFrom(
          plan
            ? this.plansService.updatePlan(plan.id, request)
            : this.plansService.createPlan({ ...request, kind: kind as PlanKind }),
        );
        this.dialogRef.close(saved);
      } catch (error) {
        this.error.set(toApiErrorMessage(error));
      }
      return undefined;
    },
  };

  /** Un plan bonificado nunca es público. */
  protected onBonifiedChange(checked: boolean): void {
    if (checked) this.planForm.isPublic().value.set(false);
  }

  protected onSubmit(event: Event): void {
    event.preventDefault();
    void submit(this.planForm, this.submission);
  }
}
