namespace ParqueSur.Notifications.Contracts.Enums;

/// <summary>Qué pasó. Viaja como string; el texto de la notificación ya viene armado en español.</summary>
public enum NotificationType
{
    MembershipCreated = 1,
    MembershipApproved = 2,
    MembershipRejected = 3,
    MembershipSuspended = 4,
    MembershipReactivated = 5,
    MembershipCancelled = 6,
    MemberAdded = 7,
    MemberApproved = 8,
    MemberRejected = 9,
    MemberRemoved = 10,
    EnrollmentCreated = 11,
    EnrollmentApproved = 12,
    EnrollmentRejected = 13,
    EnrollmentEnded = 14,
    EnrollmentCategoryChanged = 15,
    CoachAssigned = 16,
    CoachEnded = 17,
    MatchCallup = 18,
    MatchCallupRemoved = 19,
    MatchChanged = 20,
    MatchCancelled = 21,
    MatchReminder = 22,
    TrainingScheduled = 23,
    TrainingCancelled = 24,
    TrainingRestored = 25,
    PaymentRegistered = 26,
    PaymentVoided = 27,
    DuesReminder = 28,
}
