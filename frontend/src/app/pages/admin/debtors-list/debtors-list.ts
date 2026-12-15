import { Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { rxResource, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { MatTooltipModule } from '@angular/material/tooltip';
import { RouterLink } from '@angular/router';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { BillingStats } from '../../../components/billing/billing-stats';
import { ExportButton } from '../../../components/export-button/export-button';
import { BillingService } from '../../../services/billing.service';
import { NotificationsService } from '../../../services/notifications.service';
import { Debtor } from '../../../types/billing.type';
import { toApiErrorMessage } from '../../../utils/api-errors';
import { debtReminderMessage } from '../../../utils/billing';
import { formatIsoDate } from '../../../utils/dates';
import { formatMoney } from '../../../utils/money';
import { provideSpanishPaginator } from '../../../utils/paginator';
import { whatsAppUrl } from '../../../utils/phone';

const PAGE_SIZE = 20;
/** Opciones del filtro "cuotas vencidas" (1 = cualquier deuda). */
const MIN_OVERDUE_OPTIONS = [1, 2, 3] as const;

/**
 * Administración: resumen de las cuotas del mes y afiliaciones con cuotas vencidas sin pagar (las más atrasadas
 * primero), con búsqueda por el titular. Cada fila lleva al detalle de la afiliación, donde se registran los pagos, y
 * tiene "Avisar por WhatsApp": abre wa.me con el recordatorio ya escrito para mandarlo desde el teléfono del Admin
 * (deshabilitado si el titular no tiene teléfono o si, con los avisos por WhatsApp activos, no dio su consentimiento).
 */
@Component({
  selector: 'app-debtors-list',
  imports: [
    RouterLink,
    BillingStats,
    ExportButton,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatPaginatorModule,
    MatProgressSpinnerModule,
    MatSelectModule,
    MatTooltipModule,
    MatButtonModule,
  ],
  providers: [provideSpanishPaginator()],
  templateUrl: './debtors-list.html',
  styleUrls: [
    '../../page.scss',
    '../memberships-list/memberships-list.scss',
    './debtors-list.scss',
  ],
})
export class DebtorsList {
  private readonly billingService = inject(BillingService);
  private readonly notificationsService = inject(NotificationsService);

  protected readonly formatMoney = formatMoney;
  protected readonly formatIsoDate = formatIsoDate;
  protected readonly pageSize = PAGE_SIZE;
  protected readonly minOverdueOptions = MIN_OVERDUE_OPTIONS;

  /** Query param con el filtro inicial (`?minOverdue=2`); valores desconocidos se ignoran. */
  readonly minOverdueParam = input<string>(undefined, { alias: 'minOverdue' });

  protected readonly minOverdue = linkedSignal<number>(() => {
    const value = Number(this.minOverdueParam());
    return (MIN_OVERDUE_OPTIONS as readonly number[]).includes(value) ? value : 1;
  });
  protected readonly searchText = signal('');
  protected readonly page = signal(1);
  /** La búsqueda espera a que se deje de escribir. */
  private readonly search = toSignal(
    toObservable(this.searchText).pipe(debounceTime(300), distinctUntilChanged()),
    { initialValue: '' },
  );

  protected readonly debtors = rxResource({
    params: () => ({
      search: this.search(),
      minOverdue: this.minOverdue(),
      page: this.page(),
      pageSize: PAGE_SIZE,
    }),
    stream: ({ params }) => this.billingService.searchDebtors(params),
  });

  /** Descarga la planilla con los filtros aplicados (todas las páginas). */
  protected readonly exportDebtors = () =>
    this.billingService.exportDebtors({ search: this.search(), minOverdue: this.minOverdue() });

  protected readonly result = computed(() =>
    this.debtors.hasValue() ? this.debtors.value() : null,
  );
  protected readonly errorMessage = computed(() => {
    const error = this.debtors.error();
    return error ? toApiErrorMessage(error) : null;
  });

  protected setSearch(text: string): void {
    this.searchText.set(text);
    this.page.set(1);
  }

  protected setMinOverdue(value: number): void {
    this.minOverdue.set(value);
    this.page.set(1);
  }

  /** Por qué canales salen los avisos: con WhatsApp activo, solo se escribe a quien dio su consentimiento. */
  private readonly channels = rxResource({ stream: () => this.notificationsService.channels() });
  /** Mientras no se sepa (o si falla la consulta), se respeta el consentimiento. */
  private readonly whatsAppRequiresConsent = computed(
    () => !this.channels.hasValue() || this.channels.value().whatsApp,
  );

  /** Por qué no se le puede avisar por WhatsApp (el texto del tooltip), o `null` si se puede. */
  protected whatsAppBlocked(debtor: Debtor): string | null {
    if (!debtor.holderPhoneNumber) return 'Sin teléfono cargado';
    if (this.whatsAppRequiresConsent() && !debtor.holderWhatsAppConsent)
      return 'No hay consentimiento para avisarle por WhatsApp';
    return null;
  }

  /** Abre WhatsApp (la app en el celular, WhatsApp Web en la computadora) con el recordatorio ya escrito. */
  protected sendReminder(debtor: Debtor, phone: string): void {
    window.open(whatsAppUrl(phone, debtReminderMessage(debtor)), '_blank', 'noopener');
  }

  protected changePage(event: PageEvent): void {
    this.page.set(event.pageIndex + 1);
  }
}
