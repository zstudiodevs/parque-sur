import { User } from './user.type';

export interface LoginRequest {
  email: string;
  password: string;
}

export type RegisterRequest = Omit<User, 'id'> & {
  password: string;
};

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
}

export interface AuthTokens {
  accessToken: string;
  accessTokenExpiresAt: string;
  refreshToken: string;
  refreshTokenExpiresAt: string;
}
