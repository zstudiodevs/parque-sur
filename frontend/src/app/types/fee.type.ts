/** Monto mensual con vigencia (arancel de un deporte o cuota social de un plan). */
export interface Fee {
  id: string;
  amount: number;
  /** Formato yyyy-MM-dd */
  validFrom: string;
}

export type AddFeeRequest = Omit<Fee, 'id'>;
