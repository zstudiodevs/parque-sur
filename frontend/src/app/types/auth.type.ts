import { User } from './user.type';

/** Roles de autorización. Espejo de `Roles` del backend (Users.Contracts/Authorization/Roles.cs). */
export const ROLES = {
  admin: 'Admin',
  secretary: 'Secretary',
} as const;

export type Role = (typeof ROLES)[keyof typeof ROLES];

export interface LoginRequest {
  email: string;
  password: string;
}

export type RegisterRequest = Omit<User, 'id' | 'whatsAppConsentAt' | 'address' | 'streetNumber'> & {
  streetNumber: string;
  password: string;
  /** Aceptó la política de privacidad y los términos (/privacy); la API lo exige. */
  acceptPrivacyPolicy: boolean;
};

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
}

export interface ForgotPasswordRequest {
  email: string;
}

/** `token`: el del enlace del email. */
export interface ResetPasswordRequest {
  token: string;
  newPassword: string;
}

export interface AuthTokens {
  accessToken: string;
  accessTokenExpiresAt: string;
  refreshToken: string;
  refreshTokenExpiresAt: string;
}
