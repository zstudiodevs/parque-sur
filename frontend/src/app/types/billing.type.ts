/** Espejos de los enums de Billing.Contracts, serializados como string. */
export type ChargeStatus = 'Pending' | 'PartiallyPaid' | 'Paid' | 'Voided';
export type ChargeLineKind = 'Plan' | 'Sport';
export type PaymentMethod = 'Cash' | 'Transfer' | 'Other';
export type PaymentStatus = 'Active' | 'Voided';

/**
 * Estado de cuenta de una afiliación. `balance`: todo lo que falta pagar (incluida la cuota del mes que todavía no
 * venció); `overdueAmount`: la parte vencida (la deuda). Cuotas y pagos, más recientes primero.
 */
export interface Account {
  membershipId: string;
  holderUserId: string;
  holderName: string;
  balance: number;
  overdueAmount: number;
  charges: Charge[];
  payments: Payment[];
}

/** La cuota de un mes (`month`: `yyyy-MM`) con el detalle con que se generó. Vence el 10. */
export interface Charge {
  id: string;
  month: string;
  /** yyyy-MM-dd */
  dueDate: string;
  total: number;
  paidAmount: number;
  balance: number;
  status: ChargeStatus;
  /** Venció y le falta pagar. */
  isOverdue: boolean;
  lines: ChargeLine[];
  voidReason: string | null;
}

export interface ChargeLine {
  kind: ChargeLineKind;
  /** "Cuota social · Grupo familiar", "Hockey · Lucía Pérez". */
  description: string;
  amount: number;
}

export interface Payment {
  id: string;
  amount: number;
  /** yyyy-MM-dd */
  paidOn: string;
  method: PaymentMethod;
  note: string | null;
  status: PaymentStatus;
  voidReason: string | null;
  /** Instante ISO en UTC. */
  registeredAt: string;
  /** A qué cuotas se aplicó (vacío si se anuló). */
  allocations: PaymentAllocation[];
}

export interface PaymentAllocation {
  chargeId: string;
  month: string;
  amount: number;
}

/** Pago que registra un Admin; se aplica a las cuotas más viejas primero. Sin `paidOn`, hoy. */
export interface RegisterPaymentRequest {
  amount: number;
  method: PaymentMethod;
  paidOn: string | null;
  note: string | null;
}

/** Una afiliación con cuotas vencidas sin pagar. */
export interface Debtor {
  membershipId: string;
  holderUserId: string;
  holderName: string;
  holderFirstName: string;
  holderEmail: string;
  /** E.164; `null` si el titular no tiene teléfono cargado. */
  holderPhoneNumber: string | null;
  /** El titular aceptó recibir avisos por WhatsApp. */
  holderWhatsAppConsent: boolean;
  overdueCount: number;
  overdueAmount: number;
  /** yyyy-MM-dd */
  oldestDueDate: string;
  /** Todas las cuotas con saldo (también la que todavía no venció), la más vieja primero. */
  pendingCharges: PendingCharge[];
}

export interface PendingCharge {
  /** yyyy-MM */
  month: string;
  /** yyyy-MM-dd */
  dueDate: string;
  balance: number;
  isOverdue: boolean;
}

export interface DebtorSearch {
  search?: string;
  /** Mínimo de cuotas vencidas (1 por defecto). */
  minOverdue?: number;
  page?: number;
  pageSize?: number;
}

/** Resumen del mes en curso para el panel. */
export interface BillingStats {
  month: string;
  /** Ya se generaron las cuotas del mes. */
  isGenerated: boolean;
  billed: number;
  collected: number;
  pendingThisMonth: number;
  overdueAmount: number;
  membershipsUpToDate: number;
  membershipsWithDebt: number;
}
