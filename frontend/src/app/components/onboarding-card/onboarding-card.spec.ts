import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { GuidedStep, isGuidedStep, OnboardingCard } from './onboarding-card';
import { OnboardingStep } from '../../utils/onboarding';

describe('OnboardingCard', () => {
  async function render(
    step: GuidedStep,
    inputs: { sportNames?: string[]; isFamily?: boolean } = {},
  ) {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const fixture = TestBed.createComponent(OnboardingCard);
    fixture.componentRef.setInput('step', step);
    if (inputs.sportNames) fixture.componentRef.setInput('sportNames', inputs.sportNames);
    if (inputs.isFamily) fixture.componentRef.setInput('isFamily', true);
    await fixture.whenStable();
    const el: HTMLElement = fixture.nativeElement;
    return {
      fixture,
      el,
      text: el.textContent?.replace(/\s+/g, ' ') ?? '',
      current: el.querySelector('[aria-current="step"]')?.textContent?.trim(),
      link: (label: string) =>
        [...el.querySelectorAll<HTMLAnchorElement>('a')].find((a) =>
          a.textContent?.includes(label),
        ),
    };
  }

  it('invites to request a membership and lists the sports', async () => {
    const { text, current, link } = await render('request', { sportNames: ['Hockey', 'Fútbol'] });
    expect(text).toContain('Hazte socio de Parque Sur');
    expect(text).toContain('Deportes del club: Hockey, Fútbol.');
    expect(current).toContain('Hacerte socio');
    expect(link('Ver planes')?.getAttribute('href')).toBe('/membership');
  });

  it('explains that the request is being reviewed', async () => {
    const { text, link } = await render('pending', { isFamily: true });
    expect(text).toContain('Tu solicitud está en revisión');
    expect(text).toContain('puedes sumar a tu grupo familiar');
    expect(link('Ver mi solicitud')).toBeTruthy();
  });

  it('invites a new member to choose a sport, or to skip it', async () => {
    const { fixture, el, text, current, link } = await render('enroll');
    expect(text).toContain('¡Ya eres socio! Elige tu deporte');
    expect(current).toContain('Elegir tu deporte');
    expect(text).toContain('Hacerte socio (hecho)');
    expect(link('Ver deportes')?.getAttribute('href')).toBe('/membership?inscribir=true');

    const dismissed = vi.fn();
    fixture.componentInstance.dismiss.subscribe(dismissed);
    el.querySelector<HTMLButtonElement>('button')!.click();
    expect(dismissed).toHaveBeenCalled();
  });

  it('guides only until the member has a sport', () => {
    const steps: (OnboardingStep | null)[] = [
      'request',
      'pending',
      'enroll',
      'done',
      'suspended',
      null,
    ];
    expect(steps.map((s) => isGuidedStep(s))).toEqual([true, true, true, false, false, false]);
  });
});
