import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { MEMBERSHIP_LIMITS, MIXED_CATEGORY_MAX_AGE } from './validation';

export const GENERIC_ERROR = 'Algo ha fallado. Inténtalo de nuevo en unos segundos.';
export const OFFLINE_ERROR = 'No se puede conectar con el servidor. Revisa tu conexión.';

/**
 * Mensajes por `code` de los ProblemDetails de la API (nombre de la excepción del backend sin el sufijo
 * `Exception`). Los que no están aquí caen en un mensaje genérico según el status.
 */
const ERROR_CODE_MESSAGES: Record<string, string> = {
  // Textos (TextRules de Shared)
  TextTooLong: 'El texto es demasiado largo.',
  MarkupNotAllowed: 'El texto no puede tener etiquetas HTML.',
  LinkNotAllowed:
    'El nombre no puede tener enlaces ni direcciones web. Deja un espacio después de cada punto.',

  SportNameAlreadyExists: 'Ya existe un deporte con ese nombre.',
  SportsUniqueConstraint: 'Ya existe un registro con esos datos.',
  SportNotFound: 'El deporte no existe o está desactivado.',
  CategoryNotFound: 'La categoría no existe.',
  CategoryDuplicate: 'Este deporte ya tiene una categoría con ese nombre y género.',
  CategoryAgeRange: 'La edad mínima no puede ser mayor que la máxima.',
  MixedCategoryMaxAge: `Las categorías mixtas deben tener una edad máxima de ${MIXED_CATEGORY_MAX_AGE} años o menos.`,
  SportFeeNotFound: 'El arancel no existe.',
  SportFeeValidFrom: 'El nuevo arancel debe empezar después del último arancel cargado.',
  SportFeeNotRemovable: 'Solo se pueden quitar aranceles que todavía no empezaron.',
  SportFeeAmountNegative: 'El monto no puede ser negativo.',
  SportFeeAmountPrecision: 'El monto admite como máximo 2 decimales.',

  // Members: planes
  PlanNameAlreadyExists: 'Ya existe un plan con ese nombre.',
  PlanNotFound: 'El plan no existe.',
  PlanNotAvailable: 'Ese plan no está disponible.',
  FeeNotFound: 'La cuota no existe.',
  PlanFeeValidFrom: 'La nueva cuota debe empezar después de la última cargada.',
  PlanFeeNotRemovable: 'Solo se pueden quitar cuotas que todavía no empezaron.',
  PlanFeeAmountNegative: 'El monto no puede ser negativo.',
  PlanFeeAmountPrecision: 'El monto admite como máximo 2 decimales.',

  // Members: afiliaciones
  NoMembership: 'Todavía no tienes una afiliación.',
  MembershipNotFound: 'La afiliación no existe.',
  MemberNotFound: 'El miembro no existe.',
  UserAccountNotFound: 'No se encontró la cuenta del usuario.',
  UserAlreadyMember: 'Esa persona ya forma parte de una afiliación.',
  MembersUniqueConstraint: 'Esa persona ya forma parte de una afiliación.',
  MemberUserNotFound:
    'No hay ninguna cuenta con ese email. Esa persona tiene que registrarse primero.',
  MemberAlreadyInMembership: 'Esa persona ya está en este grupo.',
  NotMembershipHolder: 'Solo el titular puede gestionar la afiliación.',
  MembershipInvalidStatus: 'No se puede hacer esto en el estado actual de la afiliación.',
  MemberInvalidStatus: 'No se puede hacer esto en el estado actual del miembro.',
  FamilyHolderMinAge: `El titular de un grupo familiar debe ser mayor de ${MEMBERSHIP_LIMITS.familyHolderMinAge} años.`,
  IndividualPlanMemberLimit: 'Un plan individual solo admite al titular.',
  BonifiedPlanCannotBePublic: 'Un plan bonificado no se puede ofrecer a los socios.',
  MinorRequiresFamilyPlan: 'Los menores sin cuenta solo pueden sumarse a un grupo familiar.',
  DependentMaxAge: `Los menores sin cuenta deben tener menos de ${MEMBERSHIP_LIMITS.dependentMaxAge} años. A partir de esa edad necesitan su propia cuenta.`,
  MinorFirstNameInvalidCharacters: 'El nombre solo puede tener letras.',
  MinorLastNameInvalidCharacters: 'Los apellidos solo pueden tener letras.',
  MinorBirthDateInFuture: 'La fecha de nacimiento no puede ser futura.',
  HolderCannotBeRemoved: 'El titular no se puede quitar del grupo.',
  RejectionReasonNullOrEmpty: 'Indica el motivo del rechazo.',
  RejectionReasonMaxLength: `El motivo admite como máximo ${MEMBERSHIP_LIMITS.rejectionReason.max} caracteres.`,

  // Members: inscripciones a deportes
  EnrollmentNotFound: 'La inscripción no existe.',
  EnrollmentCategoryNotFound: 'La categoría no existe.',
  EnrollmentAlreadyExists: 'Ya está inscripto (o tiene una solicitud) en ese deporte.',
  EnrollmentInvalidStatus: 'No se puede hacer esto en el estado actual de la inscripción.',
  EnrollmentAlreadyBonified: 'El arancel de esa inscripción ya está bonificado.',
  EnrollmentNotBonified: 'El arancel de esa inscripción no está bonificado.',
  CategoryNotAvailable: 'Esa categoría o su deporte no están disponibles.',
  CategoryGenderMismatch: 'La categoría no corresponde al género del socio.',
  CategoryAgeMismatch: 'La categoría no corresponde a la edad del socio (edad al 31/12).',
  CategorySportMismatch: 'La nueva categoría tiene que ser del mismo deporte.',
  MemberNotInMembership: 'Ese socio no forma parte de tu afiliación.',
  CannotManageMember: 'Solo el titular puede gestionar los deportes de los demás miembros.',

  // Members: entrenadores
  CoachNotActiveMember:
    'Esa persona no es socia activa del club. Todo el personal tiene que ser socio para entrenar.',
  CoachAlreadyAssigned: 'Esa persona ya entrena esa categoría.',
  NotCoachOfCategory:
    'Solo quien entrena esta categoría o integra la subcomisión de su deporte puede ver su plantel.',
  CoachAssignmentNotFound: 'La asignación no existe.',
  CoachAssignmentNotEndable: 'Esa asignación ya terminó.',
  CoachCategoryNotAvailable: 'Esa categoría o su deporte no están activos.',
  CoachRoleInvalid: 'Elige el rol del entrenador.',
  CommitteeNotActiveMember:
    'Esa persona no es socia activa del club: solo los socios activos integran una subcomisión.',
  CommitteeAlreadyAssigned: 'Esa persona ya integra la subcomisión de ese deporte.',
  CommitteeAssignmentNotFound: 'La asignación no existe.',
  CommitteeAssignmentNotEndable: 'Esa asignación ya terminó.',
  CommitteeSportNotFound: 'El deporte no existe.',
  CommitteeSportNotAvailable: 'Ese deporte no está activo.',

  // Schedule: partidos y citaciones
  MatchNotFound: 'El partido no existe.',
  NotMatchManager: 'Solo los entrenadores de la categoría pueden gestionar sus partidos.',
  MatchAccessDenied:
    'Este partido no es de una categoría tuya ni tiene citado a nadie de tu grupo.',
  CannotRespondCallup: 'Solo el jugador o el titular de su grupo pueden contestar la citación.',
  MatchCategoryNotFound: 'La categoría no existe.',
  MatchCategoryNotAvailable: 'Esa categoría o su deporte no están activos.',
  CallupMemberNotPlayer: 'Solo se puede citar a jugadores con inscripción activa en la categoría.',
  MatchStartsInPast: 'El partido tiene que ser en el futuro.',
  MatchMeetAfterStart: 'La presentación tiene que ser antes del partido.',
  MatchCancelled: 'El partido está suspendido.',
  MatchAlreadyStarted: 'El partido ya empezó: no se puede cambiar.',
  MemberNotCalled: 'Ese jugador no está citado a este partido.',
  MatchOpponentNullOrEmpty: 'Escribe el rival.',
  MatchOpponentMinLength: 'El nombre del rival es demasiado corto.',
  MatchOpponentMaxLength: 'El nombre del rival es demasiado largo.',
  MatchLocationMaxLength: 'El lugar es demasiado largo.',
  MatchNotesMaxLength: 'Las indicaciones son demasiado largas.',
  CallupResponseInvalid: 'Elige si va o no va.',
  CallupNoteMaxLength: 'La aclaración es demasiado larga.',

  // Schedule: eventos del deporte
  SportEventNotFound: 'El evento no existe.',
  NotEventManager: 'Solo la subcomisión del deporte y la administración gestionan sus eventos.',
  SportEventAccessDenied:
    'Este evento no es de tu subcomisión ni está dirigido a nadie de tu grupo.',
  CannotRespondSportEvent: 'Solo el socio o el titular de su grupo pueden contestar.',
  SportEventSportNotFound: 'El deporte no existe.',
  SportEventSportNotAvailable: 'Ese deporte no está activo.',
  SportEventCategoryNotAvailable: 'Elige categorías activas del deporte.',
  SportEventMemberNotInvited: 'El evento no está dirigido a ese socio.',
  SportEventStartsInPast: 'El evento tiene que ser en el futuro.',
  SportEventEndsBeforeStart: 'El fin tiene que ser después del inicio.',
  SportEventCancelled: 'El evento está suspendido.',
  SportEventAlreadyStarted: 'El evento ya empezó: no se puede cambiar.',
  SportEventTitleNullOrEmpty: 'Escribe el nombre del evento.',
  SportEventTitleMinLength: 'El nombre del evento es demasiado corto.',
  SportEventTitleMaxLength: 'El nombre del evento es demasiado largo.',
  SportEventDescriptionMaxLength: 'La descripción es demasiado larga.',
  SportEventLocationMaxLength: 'El lugar es demasiado largo.',
  SportEventResponseInvalid: 'Elige si vas o no vas.',

  // Schedule: entrenamientos
  TrainingSlotNotFound: 'El horario de entrenamiento no existe.',
  TrainingDayInvalid: 'Elige el día.',
  TrainingEndBeforeStart: 'El entrenamiento tiene que terminar después de empezar.',
  TrainingLocationMaxLength: 'El lugar es demasiado largo.',
  TrainingCancelReasonMaxLength: 'El motivo es demasiado largo.',
  TrainingDateNotOnSlotDay: 'Ese día no hay entrenamiento en este horario.',
  TrainingDateInPast: 'Ese día ya pasó.',
  TrainingAlreadyCancelled: 'Ese entrenamiento ya está suspendido.',
  TrainingNotCancelled: 'Ese entrenamiento no está suspendido.',

  // Billing: cuotas y pagos
  BillingNoMembership: 'Todavía no tienes una afiliación.',
  BillingNotHolder: 'Las cuotas las ve el titular de la afiliación.',
  MembershipNotBillable: 'Solo se generan cuotas de afiliaciones activas o suspendidas.',
  BillingMonthFormat: 'Elige el mes.',
  BillingMonthInvalid: 'Elige el mes.',
  ChargeMonthInFuture: 'Ese mes todavía no empezó.',
  ChargeAlreadyExists: 'La afiliación ya tiene la cuota de ese mes.',
  ChargeNotFound: 'La cuota no existe.',
  ChargeVoided: 'La cuota está anulada.',
  ChargeHasPayments: 'La cuota tiene pagos aplicados: anúlalos primero.',
  ChargeLineAmountNegative: 'El monto no puede ser negativo.',
  AmountPrecision: 'El monto admite como máximo 2 decimales.',
  PaymentNotFound: 'El pago no existe.',
  PaymentAmountNotPositive: 'El monto tiene que ser mayor que cero.',
  PaymentDateInFuture: 'La fecha del pago no puede ser futura.',
  PaymentMethodInvalid: 'Elige el medio de pago.',
  PaymentNoteMaxLength: 'La nota es demasiado larga.',
  PaymentExceedsBalance: 'El pago supera lo que se debe (no se registran pagos a cuenta).',
  PaymentAlreadyVoided: 'El pago ya está anulado.',
  VoidReasonNullOrEmpty: 'Indica el motivo.',
  VoidReasonMaxLength: 'El motivo es demasiado largo.',
  // Personal (Users)
  StaffUserNotFound: 'No hay ninguna cuenta con ese email.',
  StaffRoleUnknown: 'Elige un rol.',
  StaffRoleAlreadyAssigned: 'Esa persona ya tiene ese rol.',
  StaffRoleNotAssigned: 'Esa persona ya no tiene ese rol.',
  CannotRemoveOwnAdmin: 'No puedes quitarte tu propio rol de administrador.',
};

/** Traduce un error de la API (ProblemDetails en inglés) a un mensaje para el usuario. */
export function toApiErrorMessage(error: unknown): string {
  // Los resources (rxResource) envuelven los errores que no son Error en `cause`
  if (error instanceof Error && error.cause instanceof HttpErrorResponse) error = error.cause;
  if (!(error instanceof HttpErrorResponse)) return GENERIC_ERROR;
  if (error.status === 0) return OFFLINE_ERROR;

  const code = typeof error.error?.code === 'string' ? (error.error.code as string) : '';
  if (code && ERROR_CODE_MESSAGES[code]) return ERROR_CODE_MESSAGES[code];

  switch (error.status) {
    case HttpStatusCode.Forbidden:
      return 'No tienes permisos para hacer esto.';
    case HttpStatusCode.NotFound:
      return 'No se encontró lo que buscas.';
    case HttpStatusCode.BadRequest:
      return 'Revisa los datos: alguno no es válido.';
    default:
      return GENERIC_ERROR;
  }
}
