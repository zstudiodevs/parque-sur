import { TestBed } from '@angular/core/testing';
import { ClubLogo } from './club-logo';

describe('ClubLogo', () => {
  it('renders an accessible image of the given size', async () => {
    const fixture = TestBed.createComponent(ClubLogo);
    fixture.componentRef.setInput('size', 64);
    await fixture.whenStable();

    const host = fixture.nativeElement as HTMLElement;
    expect(host.getAttribute('role')).toBe('img');
    expect(host.getAttribute('aria-label')).toBe('Club Parque Sur');
    expect(host.style.getPropertyValue('--logo-size')).toBe('64px');
  });

  it('switches the crest to black', async () => {
    const fixture = TestBed.createComponent(ClubLogo);
    fixture.componentRef.setInput('tone', 'black');
    await fixture.whenStable();

    expect((fixture.nativeElement as HTMLElement).querySelector('.mark')?.classList).toContain(
      'black',
    );
  });
});
