import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { By } from '@angular/platform-browser';
import { ExportButton } from '../../../components/export-button/export-button';
import { of } from 'rxjs';
import { debtor } from '../../../components/billing/billing.testing';
import { BillingService } from '../../../services/billing.service';
import { NotificationsService } from '../../../services/notifications.service';
import { Debtor } from '../../../types/billing.type';
import { NotificationChannels } from '../../../types/notification.type';
import { DebtorsList } from './debtors-list';

/** La descarga que el botón "Exportar a Excel" haría con los filtros actuales. */
function exportDownload(fixture: { debugElement: import('@angular/core').DebugElement }) {
  const button = fixture.debugElement.query(By.directive(ExportButton));
  return (button.componentInstance as ExportButton).download()();
}

const WHATSAPP_ON: NotificationChannels = { email: true, whatsApp: true };

async function render(
  items: Debtor[],
  {
    minOverdue,
    channels = WHATSAPP_ON,
  }: { minOverdue?: string; channels?: NotificationChannels } = {},
) {
  const searchDebtors = vi
    .fn()
    .mockReturnValue(of({ items, total: items.length, page: 1, pageSize: 20 }));
  const exportDebtors = vi.fn().mockReturnValue(of(new Blob()));
  await TestBed.configureTestingModule({
    imports: [DebtorsList],
    providers: [
      provideRouter([]),
      {
        provide: BillingService,
        useValue: { searchDebtors, exportDebtors, getStats: () => of(null) },
      },
      { provide: NotificationsService, useValue: { channels: () => of(channels) } },
    ],
  }).compileComponents();
  const fixture = TestBed.createComponent(DebtorsList);
  if (minOverdue) fixture.componentRef.setInput('minOverdue', minOverdue);
  await fixture.whenStable();
  return { fixture, el: fixture.nativeElement as HTMLElement, searchDebtors, exportDebtors };
}

describe('DebtorsList', () => {
  afterEach(() => vi.restoreAllMocks());

  it('applies the minimum of overdue charges from the query params', async () => {
    const { searchDebtors } = await render([], { minOverdue: '2' });

    expect(searchDebtors).toHaveBeenCalledWith(expect.objectContaining({ minOverdue: 2 }));
  });

  it('opens WhatsApp with the reminder already written', async () => {
    const open = vi.spyOn(window, 'open').mockReturnValue(null);
    const { el } = await render([debtor()]);

    const button = el.querySelector<HTMLButtonElement>('button.notify');
    expect(button?.getAttribute('aria-label')).toBe('Avisar por WhatsApp a Juana Pérez');
    button!.click();

    expect(open).toHaveBeenCalledOnce();
    const [url, target] = open.mock.calls[0];
    expect(target).toBe('_blank');
    const link = new URL(String(url));
    expect(link.origin + link.pathname).toBe('https://wa.me/5491123456789');
    expect(link.searchParams.get('text')).toContain('Hola, Juana.');
    expect(link.searchParams.get('text')).toContain('julio $ 11.500, agosto $ 10.500');
  });

  it('cannot remind a holder without a phone', async () => {
    const open = vi.spyOn(window, 'open').mockReturnValue(null);
    const { el } = await render([debtor({ holderPhoneNumber: null })]);

    const wrapper = el.querySelector<HTMLElement>('span.notify');
    const button = wrapper?.querySelector('button');
    expect(button?.disabled).toBe(true);
    expect(button?.getAttribute('aria-label')).toBe(
      'Avisar por WhatsApp a Juana Pérez: Sin teléfono cargado',
    );
    button!.click();
    expect(open).not.toHaveBeenCalled();
  });

  it('with WhatsApp notices on, cannot remind a holder without consent', async () => {
    const open = vi.spyOn(window, 'open').mockReturnValue(null);
    const { el } = await render([debtor({ holderWhatsAppConsent: false })]);

    const button = el.querySelector<HTMLButtonElement>('span.notify button');
    expect(button?.disabled).toBe(true);
    expect(button?.getAttribute('aria-label')).toBe(
      'Avisar por WhatsApp a Juana Pérez: No hay consentimiento para avisarle por WhatsApp',
    );
    button!.click();
    expect(open).not.toHaveBeenCalled();
  });

  it('with WhatsApp notices off, the consent is not needed', async () => {
    const { el } = await render([debtor({ holderWhatsAppConsent: false })], {
      channels: { email: true, whatsApp: false },
    });

    expect(el.querySelector<HTMLButtonElement>('button.notify')?.disabled).toBe(false);
  });

  it('exports with the filters applied', async () => {
    const { fixture, exportDebtors } = await render([], { minOverdue: '3' });

    exportDownload(fixture).subscribe();

    expect(exportDebtors).toHaveBeenCalledWith({ search: '', minOverdue: 3 });
  });
});
