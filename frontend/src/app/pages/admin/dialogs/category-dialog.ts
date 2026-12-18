import { Component, computed, inject, signal } from '@angular/core';
import {
  form,
  FormField,
  FormSubmitOptions,
  maxLength,
  minLength,
  required,
  submit,
  validate,
} from '@angular/forms/signals';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { firstValueFrom } from 'rxjs';
import { SportsService } from '../../../services/sports.service';
import {
  Category,
  CATEGORY_GENDER_OPTIONS,
  CategoryGender,
  SaveCategoryRequest,
} from '../../../types/sport.type';
import { toApiErrorMessage } from '../../../utils/api-errors';
import { parseAge } from '../../../utils/sports';
import { labelRule } from '../../../utils/safe-text';
import { MIXED_CATEGORY_MAX_AGE, SPORT_LIMITS as L } from '../../../utils/validation';

export interface CategoryDialogData {
  sportId: string;
  /** Categoría a editar; sin ella, el diálogo crea una nueva. */
  category?: Category;
}

interface CategoryModel {
  name: string;
  gender: CategoryGender | '';
  /** Texto del input: vacío = sin límite. */
  minAge: string;
  maxAge: string;
}

const AGE_MESSAGE = `Un número entre ${L.age.min} y ${L.age.max}`;

const isInvalidAge = (text: string) => {
  const age = parseAge(text);
  return age !== null && (Number.isNaN(age) || age < L.age.min || age > L.age.max);
};

/** Alta o edición de una categoría. Se cierra con la categoría guardada. */
@Component({
  selector: 'app-category-dialog',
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
  templateUrl: './category-dialog.html',
  styleUrl: '../../../components/dialog-form.scss',
})
export class CategoryDialog {
  protected readonly data = inject<CategoryDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<CategoryDialog, Category>>(MatDialogRef);
  private readonly sportsService = inject(SportsService);

  protected readonly genderOptions = CATEGORY_GENDER_OPTIONS;
  protected readonly mixedMaxAge = MIXED_CATEGORY_MAX_AGE;
  protected readonly error = signal<string | null>(null);

  protected readonly model = signal<CategoryModel>({
    name: this.data.category?.name ?? '',
    gender: this.data.category?.gender ?? '',
    minAge: this.data.category?.minAge?.toString() ?? '',
    maxAge: this.data.category?.maxAge?.toString() ?? '',
  });

  protected readonly categoryForm = form(this.model, (path) => {
    required(path.name, { message: 'Introduce un nombre' });
    minLength(path.name, L.categoryName.min, {
      message: `Mínimo ${L.categoryName.min} caracteres`,
    });
    maxLength(path.name, L.categoryName.max, {
      message: `Máximo ${L.categoryName.max} caracteres`,
    });
    labelRule(path.name);

    required(path.gender, { message: 'Elige una opción' });

    validate(path.minAge, ({ value }) =>
      isInvalidAge(value()) ? { kind: 'age', message: AGE_MESSAGE } : undefined,
    );
    validate(path.maxAge, ({ value, valueOf }) => {
      if (isInvalidAge(value())) return { kind: 'age', message: AGE_MESSAGE };

      const maxAge = parseAge(value());
      const minAge = parseAge(valueOf(path.minAge));
      if (minAge !== null && maxAge !== null && minAge > maxAge) {
        return { kind: 'ageRange', message: 'No puede ser menor que la mínima' };
      }
      if (
        valueOf(path.gender) === 'Mixed' &&
        (maxAge === null || maxAge > MIXED_CATEGORY_MAX_AGE)
      ) {
        return { kind: 'mixedMaxAge', message: `Máximo ${MIXED_CATEGORY_MAX_AGE} en mixtas` };
      }
      return undefined;
    });
  });

  protected readonly submitting = computed(() => this.categoryForm().submitting());
  protected readonly isMixed = computed(() => this.model().gender === 'Mixed');

  private readonly submission: FormSubmitOptions<unknown, CategoryModel> = {
    action: async () => {
      this.error.set(null);
      const request = toRequest(this.model());
      const { sportId, category } = this.data;
      try {
        const saved = await firstValueFrom(
          category
            ? this.sportsService.updateCategory(sportId, category.id, request)
            : this.sportsService.addCategory(sportId, request),
        );
        this.dialogRef.close(saved);
      } catch (error) {
        this.error.set(toApiErrorMessage(error));
      }
      return undefined;
    },
  };

  protected onSubmit(event: Event): void {
    event.preventDefault();
    void submit(this.categoryForm, this.submission);
  }
}

function toRequest(model: CategoryModel): SaveCategoryRequest {
  return {
    name: model.name.trim(),
    gender: model.gender as CategoryGender,
    minAge: parseAge(model.minAge),
    maxAge: parseAge(model.maxAge),
  };
}
