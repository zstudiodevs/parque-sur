import { computed, Injectable, signal } from '@angular/core';
import { AuthTokens, ROLES } from '../types/auth.type';
import { User } from '../types/user.type';

const ACCESS_TOKEN_KEY = 'parquesur.accessToken';
const REFRESH_TOKEN_KEY = 'parquesur.refreshToken';
const ROLE_CLAIMS = ['role', 'http://schemas.microsoft.com/ws/2008/06/identity/claims/role'];

/** Estado de la sesión. Los tokens se persisten en localStorage para sobrevivir a recargas. */
@Injectable({
  providedIn: 'root',
})
export class AuthStore {
  private readonly _accessToken = signal<string | null>(readStorage(ACCESS_TOKEN_KEY));
  private readonly _refreshToken = signal<string | null>(readStorage(REFRESH_TOKEN_KEY));
  private readonly _user = signal<User | null>(null);

  readonly accessToken = this._accessToken.asReadonly();
  readonly refreshToken = this._refreshToken.asReadonly();
  readonly user = this._user.asReadonly();
  readonly isAuthenticated = computed(() => !!this._accessToken());
  readonly roles = computed(() => readRoles(this._accessToken()));
  /** Todo lo de la oficina más el personal (dar y quitar roles). */
  readonly isAdmin = computed(() => this.roles().includes(ROLES.admin));
  /** Personal de administración (Admin o Secretaría): la sección "Administración". */
  readonly isStaff = computed(() => this.isAdmin() || this.roles().includes(ROLES.secretary));

  setTokens(tokens: Pick<AuthTokens, 'accessToken' | 'refreshToken'>): void {
    this._accessToken.set(tokens.accessToken);
    this._refreshToken.set(tokens.refreshToken);
    writeStorage(ACCESS_TOKEN_KEY, tokens.accessToken);
    writeStorage(REFRESH_TOKEN_KEY, tokens.refreshToken);
  }

  setUser(user: User | null): void {
    this._user.set(user);
  }

  clear(): void {
    this._accessToken.set(null);
    this._refreshToken.set(null);
    this._user.set(null);
    writeStorage(ACCESS_TOKEN_KEY, null);
    writeStorage(REFRESH_TOKEN_KEY, null);
  }
}

function readStorage(key: string): string | null {
  try {
    return localStorage.getItem(key);
  } catch {
    return null;
  }
}

function writeStorage(key: string, value: string | null): void {
  try {
    if (value === null) localStorage.removeItem(key);
    else localStorage.setItem(key, value);
  } catch {
    // localStorage no disponible (modo privado, bloqueado): la sesión solo vive en memoria
  }
}

/** Lee los roles del payload del JWT. No valida la firma: eso lo hace el backend. */
function readRoles(token: string | null): string[] {
  if (!token) return [];
  try {
    const payload = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
    const claims = JSON.parse(atob(payload)) as Record<string, unknown>;
    const value = ROLE_CLAIMS.map((claim) => claims[claim]).find((v) => v !== undefined);
    if (Array.isArray(value)) return value.map(String);
    return typeof value === 'string' ? [value] : [];
  } catch {
    return [];
  }
}
