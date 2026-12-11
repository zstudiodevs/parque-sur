/** Qué pasó. El texto (`title`, `body`) ya viene armado en español desde la API. */
export type NotificationType =
  | 'MembershipCreated'
  | 'MembershipApproved'
  | 'MembershipRejected'
  | 'MembershipSuspended'
  | 'MembershipReactivated'
  | 'MembershipCancelled'
  | 'MembershipPlanChanged'
  | 'MemberAdded'
  | 'MemberApproved'
  | 'MemberRejected'
  | 'MemberRemoved'
  | 'EnrollmentCreated'
  | 'EnrollmentApproved'
  | 'EnrollmentRejected'
  | 'EnrollmentEnded'
  | 'EnrollmentCategoryChanged'
  | 'EnrollmentBonified'
  | 'EnrollmentBonificationRemoved'
  | 'CoachAssigned'
  | 'CoachEnded'
  | 'CommitteeAssigned'
  | 'CommitteeEnded'
  | 'MatchCallup'
  | 'MatchCallupRemoved'
  | 'MatchChanged'
  | 'MatchCancelled'
  | 'MatchReminder'
  | 'TrainingScheduled'
  | 'TrainingCancelled'
  | 'TrainingRestored'
  | 'PaymentRegistered'
  | 'PaymentVoided'
  | 'DuesReminder'
  | 'SportEventCreated'
  | 'SportEventChanged'
  | 'SportEventCancelled';

/** Por dónde salen los avisos además de la app (configuración del servidor, `GET /api/Notifications/channels`). */
export interface NotificationChannels {
  email: boolean;
  whatsApp: boolean;
}

/** Notificación del usuario (`AppNotification` para no chocar con la `Notification` del navegador). */
export interface AppNotification {
  id: string;
  type: NotificationType;
  title: string;
  body: string;
  /** Ruta interna de la app a la que lleva (p. ej. `/membership`), o null. */
  link: string | null;
  /** Instante ISO en UTC (con `Z`). */
  createdAt: string;
  readAt: string | null;
}

export interface UnreadCount {
  count: number;
}
