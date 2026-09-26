/** Espejo del enum `Gender` del backend (ParqueSur.Shared), serializado como string. */
export type Gender = 'Male' | 'Female';

export const GENDER_OPTIONS: readonly { value: Gender; label: string }[] = [
  { value: 'Female', label: 'Femenino' },
  { value: 'Male', label: 'Masculino' },
];

export interface User {
  id: string;
  firstName: string;
  lastName: string;
  email: string;
  address: string;
  city: string;
  /** Formato yyyy-MM-dd */
  birthDate: string;
  gender: Gender;
  phoneNumber: string;
}

/** Datos editables del perfil (`PUT /api/Users/me`): todo menos el Id y el email. */
export type UpdateProfileRequest = Omit<User, 'id' | 'email'>;
