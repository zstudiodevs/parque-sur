import { Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import {
  disabled,
  form,
  FormField,
  FormSubmitOptions,
  required,
  submit,
  validate,
} from '@angular/forms/signals';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { firstValueFrom, Observable } from 'rxjs';
import { SportsService } from '../../services/sports.service';
import { Member, Membership } from '../../types/membership.type';
import { toApiErrorMessage } from '../../utils/api-errors';
import { categoryMismatch, sportAgeFrom } from '../../utils/membership';
import { formatMoney } from '../../utils/money';
import { describeAgeRange } from '../../utils/sports';

export interface EnrollDialogData {
  member: Member;
  /** Deportes en los que ya tiene una inscripción viva: no se ofrecen. */
  excludedSportIds?: string[];
  /** Cambio de categoría: el deporte queda fijo y se parte de la categoría actual. */
  change?: { sportId: string; categoryId: string };
  save: (categoryId: string) => Observable<Membership>;
}

interface EnrollModel {
  sportId: string;
  categoryId: string;
}

/**
 * Inscripción de un miembro a un deporte, o cambio de categoría. Solo deja elegir categorías que aceptan el género
 * y la edad deportiva del miembro (las demás se muestran deshabilitadas con el motivo). Se cierra con la afiliación.
 */
@Component({
  selector: 'app-enroll-dialog',
  imports: [
    FormField,
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatIconModule,
    MatProgressSpinnerModule,
    MatSelectModule,
  ],
  templateUrl: './enroll-dialog.html',
  styleUrls: ['../dialog-form.scss', './enroll-dialog.scss'],
})
export class EnrollDialog {
  protected readonly data = inject<EnrollDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<EnrollDialog, Membership>>(MatDialogRef);
  private readonly sportsService = inject(SportsService);

  protected readonly formatMoney = formatMoney;
  protected readonly describeAgeRange = describeAgeRange;
  protected readonly sportAge = sportAgeFrom(this.data.member.birthDate);
  protected readonly genderLabel = this.data.member.gender === 'Female' ? 'Femenino' : 'Masculino';

  private readonly sports = rxResource({ stream: () => this.sportsService.getSports() });
  /** Deportes activos que se pueden elegir (sin los que ya tiene; en un cambio, solo el suyo). */
  protected readonly sportOptions = computed(() => {
    const sports = this.sports.hasValue() ? this.sports.value() : [];
    const { change, excludedSportIds = [] } = this.data;
    return change
      ? sports.filter((s) => s.id === change.sportId)
      : sports.filter((s) => !excludedSportIds.includes(s.id));
  });
  protected readonly loading = computed(() => this.sports.isLoading());

  protected readonly error = signal<string | null>(null);
  protected readonly model = signal<EnrollModel>({
    sportId: this.data.change?.sportId ?? '',
    categoryId: this.data.change?.categoryId ?? '',
  });

  protected readonly selectedSport = computed(() =>
    this.sportOptions().find((s) => s.id === this.model().sportId),
  );
  /** Categorías del deporte elegido, con el motivo por el que no puede entrar en cada una (o null). */
  protected readonly categoryOptions = computed(() =>
    (this.selectedSport()?.categories ?? []).map((category) => ({
      category,
      mismatch: categoryMismatch(category, this.data.member),
    })),
  );
  /** Categoría elegida, para el texto del select cerrado ("1ra A · Todas las edades"). */
  protected readonly selectedCategory = computed(
    () => this.categoryOptions().find((o) => o.category.id === this.model().categoryId)?.category,
  );

  protected readonly enrollForm = form(this.model, (path) => {
    // En un cambio de categoría el deporte no se toca
    disabled(path.sportId, () => !!this.data.change);
    required(path.sportId, { message: 'Elige un deporte' });
    required(path.categoryId, { message: 'Elige una categoría' });
    validate(path.categoryId, ({ value }) => {
      const option = this.categoryOptions().find((o) => o.category.id === value());
      return value() && !option
        ? { kind: 'category', message: 'Elige una categoría del deporte' }
        : undefined;
    });
  });

  protected readonly submitting = computed(() => this.enrollForm().submitting());

  protected changeSport(sportId: string): void {
    this.model.set({ sportId, categoryId: '' });
  }

  private readonly submission: FormSubmitOptions<unknown, EnrollModel> = {
    action: async () => {
      this.error.set(null);
      try {
        const membership = await firstValueFrom(this.data.save(this.model().categoryId));
        this.dialogRef.close(membership);
      } catch (error) {
        this.error.set(toApiErrorMessage(error));
      }
      return undefined;
    },
  };

  protected onSubmit(event: Event): void {
    event.preventDefault();
    void submit(this.enrollForm, this.submission);
  }
}
