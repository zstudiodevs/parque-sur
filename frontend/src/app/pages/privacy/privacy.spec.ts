import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuthStore } from '../../stores/auth.store';
import { CLUB_CONTACT, Privacy } from './privacy';

describe('Privacy', () => {
  const render = async (authenticated: boolean) => {
    await TestBed.configureTestingModule({
      imports: [Privacy],
      providers: [
        provideRouter([]),
        { provide: AuthStore, useValue: { isAuthenticated: signal(authenticated) } },
      ],
    }).compileComponents();
    const fixture = TestBed.createComponent(Privacy);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  };

  it('shows the club as responsible, its contact and the legal notice of Ley 25.326', async () => {
    const el = await render(false);

    expect(el.querySelector('h1')?.textContent).toContain('Privacidad y términos de uso');
    expect(el.textContent).toContain(CLUB_CONTACT.cuit);
    expect(el.querySelector(`a[href="mailto:${CLUB_CONTACT.email}"]`)).not.toBeNull();
    expect(el.querySelector(`a[href="${CLUB_CONTACT.phoneHref}"]`)).not.toBeNull();
    expect(el.textContent).toContain('Agencia de Acceso a la Información Pública');
  });

  it('goes back to the registration without a session and home with one', async () => {
    const guest = await render(false);
    expect(guest.querySelector('.topbar a[mat-button]')?.getAttribute('href')).toBe('/register');

    TestBed.resetTestingModule();
    const member = await render(true);
    expect(member.querySelector('.topbar a[mat-button]')?.getAttribute('href')).toBe('/');
  });
});
