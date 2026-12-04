import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { AuthStore } from '../../stores/auth.store';
import { BottomBar } from './bottom-bar';

@Component({ template: '' })
class Blank {}

/** JWT sin firmar: AuthStore solo lee los claims. */
function fakeJwt(payload: Record<string, unknown>): string {
  const encode = (value: object) => btoa(JSON.stringify(value)).replace(/=+$/, '');
  return `${encode({ alg: 'HS256', typ: 'JWT' })}.${encode(payload)}.signature`;
}

async function render(url: string, admin: boolean, attentionLink: string | null = null) {
  TestBed.configureTestingModule({
    providers: [provideRouter([{ path: '**', component: Blank }])],
  });
  if (admin) {
    TestBed.inject(AuthStore).setTokens({
      accessToken: fakeJwt({ role: 'Admin' }),
      refreshToken: 'r',
    });
  }
  await TestBed.inject(Router).navigateByUrl(url);
  const fixture = TestBed.createComponent(BottomBar);
  fixture.componentRef.setInput('attentionLink', attentionLink);
  await fixture.whenStable();
  return fixture.nativeElement as HTMLElement;
}

const labels = (el: HTMLElement) =>
  [...el.querySelectorAll('.nav-link')].map((link) => link.getAttribute('aria-label'));

describe('BottomBar', () => {
  afterEach(() => TestBed.inject(AuthStore).clear());

  it('shows the account destinations and marks the current one', async () => {
    const el = await render('/membership', false);

    expect(labels(el)).toEqual(['Inicio', 'Mi afiliación', 'Mi perfil']);
    expect(el.querySelector('.nav-link.active')?.getAttribute('aria-label')).toBe('Mi afiliación');
    expect(el.querySelector('[aria-current=page]')?.getAttribute('aria-label')).toBe(
      'Mi afiliación',
    );
  });

  it('only marks "Inicio" on the exact home url', async () => {
    const el = await render('/profile', false);

    expect(el.querySelector('.nav-link.active')?.getAttribute('aria-label')).toBe('Mi perfil');
  });

  it('shows the main admin destinations plus "Más", active when the current one is inside', async () => {
    const el = await render('/admin/plans/p1', true);

    expect(labels(el)).toEqual(['Panel', 'Afiliaciones', 'Inscripciones', 'Más destinos']);
    expect(el.querySelector('.nav-link.active')?.getAttribute('aria-label')).toBe('Más destinos');
  });

  it('does not mark "Panel" inside other admin screens', async () => {
    const el = await render('/admin/memberships', true);

    expect(el.querySelector('.nav-link.active')?.getAttribute('aria-label')).toBe('Afiliaciones');
  });

  it('marks the destination with a pending step', async () => {
    const el = await render('/', false, '/membership');

    expect(labels(el)).toEqual(['Inicio', 'Mi afiliación: tienes un paso pendiente', 'Mi perfil']);
    expect(el.querySelectorAll('.attention-dot')).toHaveLength(1);
  });

  it('marks "Más" when the destination with a pending step is inside', async () => {
    const el = await render('/', true, '/membership');

    expect(
      el.querySelector('[aria-label="Más destinos: hay un paso pendiente"] .attention-dot'),
    ).not.toBeNull();
  });
});
