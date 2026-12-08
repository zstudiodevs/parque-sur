import { Component, viewChild } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatMenu, MatMenuModule } from '@angular/material/menu';
import { provideRouter } from '@angular/router';
import { AuthStore } from '../../stores/auth.store';
import { SideNav } from './side-nav';

/** El sidenav recibe el menú de usuario del layout. */
@Component({
  imports: [MatMenuModule, SideNav],
  template: `
    <app-side-nav [userMenu]="menu" [isCoach]="isCoach" [attentionLink]="attentionLink" />
    <mat-menu #menu="matMenu"><button mat-menu-item>Salir</button></mat-menu>
  `,
})
class Host {
  readonly menu = viewChild.required(MatMenu);
  isCoach = false;
  attentionLink: string | null = null;
}

function fakeJwt(payload: Record<string, unknown>): string {
  const encode = (value: object) => btoa(JSON.stringify(value)).replace(/=+$/, '');
  return `${encode({ alg: 'HS256', typ: 'JWT' })}.${encode(payload)}.signature`;
}

async function render(
  admin: boolean | 'Secretary',
  coach = false,
  attentionLink: string | null = null,
) {
  TestBed.configureTestingModule({ providers: [provideRouter([])] });
  const store = TestBed.inject(AuthStore);
  if (admin) {
    const role = admin === true ? 'Admin' : admin;
    store.setTokens({ accessToken: fakeJwt({ role }), refreshToken: 'r' });
  }
  store.setUser({
    id: 'u1',
    firstName: 'Ana',
    lastName: 'Pérez',
    email: 'ana@parquesur.test',
    address: 'Rosario - Calle 1',
    street: 'Calle',
    streetNumber: '1',
    unit: null,
    city: 'Rosario',
    birthDate: '1990-01-01',
    gender: 'Female',
    phoneNumber: '+5493410000000',
    whatsAppConsentAt: null,
  });
  const fixture = TestBed.createComponent(Host);
  fixture.componentInstance.isCoach = coach;
  fixture.componentInstance.attentionLink = attentionLink;
  await fixture.whenStable();
  return fixture.nativeElement as HTMLElement;
}

const sections = (el: HTMLElement) =>
  [...el.querySelectorAll('.group')].map((group) => ({
    title: group.querySelector('.section')?.textContent,
    links: [...group.querySelectorAll('.nav-link')].map((l) => l.getAttribute('aria-label')),
  }));

describe('SideNav', () => {
  afterEach(() => TestBed.inject(AuthStore).clear());

  it('shows only the account section to a regular user', async () => {
    const el = await render(false);

    expect(sections(el)).toEqual([
      { title: 'Mi cuenta', links: ['Inicio', 'Mi afiliación', 'Mi perfil'] },
    ]);
  });

  it('shows the administration section first to admins', async () => {
    const el = await render(true);

    expect(sections(el).map((s) => s.title)).toEqual(['Administración', 'Mi cuenta']);
    expect(sections(el)[0].links).toEqual([
      'Panel',
      'Afiliaciones',
      'Inscripciones',
      'Cuotas',
      'Planes',
      'Deportes',
      'Personal',
    ]);
  });

  it('shows the administration section without "Personal" to the secretary', async () => {
    const el = await render('Secretary');

    expect(sections(el).map((s) => s.title)).toEqual(['Administración', 'Mi cuenta']);
    expect(sections(el)[0].links).not.toContain('Personal');
    expect(sections(el)[0].links).toContain('Cuotas');
  });

  it('shows the user with the initials and opens the user menu', async () => {
    const el = await render(false);
    const user = el.querySelector<HTMLButtonElement>('.user')!;

    expect(user.querySelector('.avatar')?.textContent?.trim()).toBe('AP');
    expect(user.textContent).toContain('ana@parquesur.test');
    user.click();
    expect(document.querySelector('.mat-mdc-menu-panel')?.textContent).toContain('Salir');
  });

  it('shows the coach section between administration and the account', async () => {
    const el = await render(true, true);

    expect(sections(el).map((s) => s.title)).toEqual(['Administración', 'Entrenador', 'Mi cuenta']);
    expect(sections(el)[1].links).toEqual(['Mis categorías']);
  });

  it('marks the destination with a pending step', async () => {
    const el = await render(false, false, '/membership');

    const link = el.querySelector('.nav-link[href="/membership"]')!;
    expect(link.getAttribute('aria-label')).toBe('Mi afiliación: tienes un paso pendiente');
    expect(link.querySelector('.attention-dot')).not.toBeNull();
    expect(el.querySelectorAll('.attention-dot')).toHaveLength(1);
  });
});
