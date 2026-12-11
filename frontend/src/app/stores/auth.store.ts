import { computed, Injectable, signal } from '@angular/core';
import { AuthTokens, ROLES } from '../types/auth.type';
import { User } from '../types/user.type';

const ACCESS_TOKEN_KEY = 'parquesur.accessToken';
const REFRESH_TOKEN_KEY = 'parquesur.refreshToken';
const ROLE_CLAIMS = ['role', 'http://schemas.microsoft.com/ws/2008/06/identity/claims/role'];

/**
 * Estado de la sesión. Con "Recordarme" (por defecto) los tokens van a `localStorage` y la sesión sobrevive a cerrar
 * el navegador; sin él, a `sessionStorage`: aguanta recargas, pero se pierde al cerrar la pestaña o el navegador
 * (para una computadora compartida). Los tokens renovados se guardan donde estaban.
 */
@Injectable({
  providedIn: 'root',
})
export class AuthStore {
  /** `false` si la sesión se inició sin "Recordarme". */
  private remember =
    readStorage(safeStorage('local'), ACCESS_TOKEN_KEY) !== null || !hasSessionTokens();
  private readonly _accessToken = signal<string | null>(
    readStorage(this.storage(), ACCESS_TOKEN_KEY),
  );
  private readonly _refreshToken = signal<string | null>(
    readStorage(this.storage(), REFRESH_TOKEN_KEY),
  );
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

  /**
   * Guarda los tokens. `remember` lo indica el login; sin él (refresh, cambio de contraseña) se conservan donde
   * estaban.
   */
  setTokens(tokens: Pick<AuthTokens, 'accessToken' | 'refreshToken'>, remember?: boolean): void {
    if (remember !== undefined && remember !== this.remember) {
      this.removeTokens();
      this.remember = remember;
    }
    this._accessToken.set(tokens.accessToken);
    this._refreshToken.set(tokens.refreshToken);
    writeStorage(this.storage(), ACCESS_TOKEN_KEY, tokens.accessToken);
    writeStorage(this.storage(), REFRESH_TOKEN_KEY, tokens.refreshToken);
  }

  setUser(user: User | null): void {
    this._user.set(user);
  }

  clear(): void {
    this._accessToken.set(null);
    this._refreshToken.set(null);
    this._user.set(null);
    this.removeTokens();
    this.remember = true;
  }

  private storage(): Storage | null {
    return safeStorage(this.remember ? 'local' : 'session');
  }

  private removeTokens(): void {
    for (const storage of [safeStorage('local'), safeStorage('session')]) {
      writeStorage(storage, ACCESS_TOKEN_KEY, null);
      writeStorage(storage, REFRESH_TOKEN_KEY, null);
    }
  }
}

function safeStorage(kind: 'local' | 'session'): Storage | null {
  try {
    return kind === 'local' ? localStorage : sessionStorage;
  } catch {
    return null;
  }
}

function hasSessionTokens(): boolean {
  return readStorage(safeStorage('session'), ACCESS_TOKEN_KEY) !== null;
}

function readStorage(storage: Storage | null, key: string): string | null {
  try {
    return storage?.getItem(key) ?? null;
  } catch {
    return null;
  }
}

function writeStorage(storage: Storage | null, key: string, value: string | null): void {
  try {
    if (value === null) storage?.removeItem(key);
    else storage?.setItem(key, value);
  } catch {
    // Almacenamiento no disponible (modo privado, bloqueado): la sesión solo vive en memoria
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
