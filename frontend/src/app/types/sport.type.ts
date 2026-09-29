import { AddFeeRequest, Fee } from './fee.type';

/** Espejo del enum `CategoryGender` del backend (ParqueSur.Shared), serializado como string. */
export type CategoryGender = 'Male' | 'Female' | 'Mixed';

export const CATEGORY_GENDER_OPTIONS: readonly {
  value: CategoryGender;
  label: string;
  plural: string;
}[] = [
  { value: 'Female', label: 'Femenina', plural: 'Femeninas' },
  { value: 'Male', label: 'Masculina', plural: 'Masculinas' },
  { value: 'Mixed', label: 'Mixta', plural: 'Mixtas' },
];

/** Arancel mensual que el deporte suma a la cuota social. */
export type SportFee = Fee;

export interface Category {
  id: string;
  name: string;
  gender: CategoryGender;
  /** Edad deportiva (edad al 31/12 del año) mínima, inclusive. null = sin límite. */
  minAge: number | null;
  /** Edad deportiva máxima, inclusive. null = sin límite. */
  maxAge: number | null;
  isActive: boolean;
}

export interface Sport {
  id: string;
  name: string;
  isActive: boolean;
  /** Arancel vigente hoy, o null si todavía no hay ninguno. */
  currentFee: SportFee | null;
  categories: Category[];
}

export interface SaveSportRequest {
  name: string;
}

export type SaveCategoryRequest = Omit<Category, 'id' | 'isActive'>;

export type AddSportFeeRequest = AddFeeRequest;
