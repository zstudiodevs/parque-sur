import { Component, computed, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { Enrollment, Member, MembershipStatus } from '../../types/membership.type';
import {
  ageFrom,
  ENROLLMENT_STATUS,
  formatMemberNumber,
  isLivingEnrollment,
  isLivingMember,
  isLivingMembership,
  MEMBER_STATUS,
} from '../../utils/membership';

export interface EnrollmentAction {
  member: Member;
  enrollment: Enrollment;
}

/**
 * Miembros de una afiliación con sus deportes. `mode`:
 * - `holder`: el titular quita miembros (no a sí mismo) y gestiona los deportes de todos.
 * - `admin`: además aprueba/rechaza miembros e inscripciones, cambia categorías y bonifica aranceles.
 * - `readonly`: el grupo es de solo lectura, salvo los deportes del propio usuario (`selfUserId`).
 */
@Component({
  selector: 'app-member-list',
  imports: [MatButtonModule, MatIconModule, MatMenuModule],
  templateUrl: './member-list.html',
  styleUrls: ['../../pages/page.scss', './member-list.scss'],
})
export class MemberList {
  readonly members = input.required<Member[]>();
  readonly membershipStatus = input.required<MembershipStatus>();
  readonly mode = input<'holder' | 'admin' | 'readonly'>('readonly');
  /** Usuario de la sesión: en modo `readonly` puede gestionar sus propios deportes. */
  readonly selfUserId = input<string | null>(null);

  readonly remove = output<Member>();
  readonly approve = output<Member>();
  readonly reject = output<Member>();
  readonly enroll = output<Member>();
  readonly endEnrollment = output<EnrollmentAction>();
  readonly approveEnrollment = output<EnrollmentAction>();
  readonly rejectEnrollment = output<EnrollmentAction>();
  readonly changeCategory = output<EnrollmentAction>();
  readonly bonifyEnrollment = output<EnrollmentAction>();
  readonly unbonifyEnrollment = output<EnrollmentAction>();

  protected readonly memberStatus = MEMBER_STATUS;
  protected readonly enrollmentStatus = ENROLLMENT_STATUS;
  protected readonly formatMemberNumber = formatMemberNumber;
  protected readonly ageFrom = ageFrom;
  protected readonly isLivingMember = isLivingMember;
  protected readonly isLivingEnrollment = isLivingEnrollment;

  /** Los vivos primero (el titular encabeza); después, los que ya no están. */
  protected readonly sorted = computed(() => {
    const members = this.members();
    return [
      ...members.filter((m) => isLivingMember(m.status)),
      ...members.filter((m) => !isLivingMember(m.status)),
    ];
  });

  /** Deportes a mostrar: los vivos y los rechazados (las bajas son historial); nada de quien ya no está en el grupo. */
  protected visibleEnrollments(member: Member): Enrollment[] {
    if (!isLivingMember(member.status)) return [];
    return member.enrollments.filter((e) => e.status !== 'Ended');
  }

  protected canRemove(member: Member): boolean {
    return (
      this.mode() !== 'readonly' &&
      !member.isHolder &&
      isLivingMember(member.status) &&
      isLivingMembership(this.membershipStatus())
    );
  }

  /** Los miembros agregados a una afiliación ya activa se aprueban de a uno (los de una pendiente, con ella). */
  protected canReview(member: Member): boolean {
    return (
      this.mode() === 'admin' && member.status === 'Pending' && this.membershipStatus() === 'Active'
    );
  }

  /** Inscribir: miembros activos de una afiliación activa, si el usuario gestiona sus deportes. */
  protected canEnroll(member: Member): boolean {
    return (
      this.managesSports(member) &&
      member.status === 'Active' &&
      this.membershipStatus() === 'Active'
    );
  }

  protected canEnd(member: Member, enrollment: Enrollment): boolean {
    return (
      this.managesSports(member) &&
      isLivingEnrollment(enrollment.status) &&
      this.membershipAllowsChanges()
    );
  }

  protected canReviewEnrollment(enrollment: Enrollment): boolean {
    return (
      this.mode() === 'admin' &&
      enrollment.status === 'Pending' &&
      this.membershipStatus() === 'Active'
    );
  }

  protected canChangeCategory(enrollment: Enrollment): boolean {
    return (
      this.mode() === 'admin' &&
      isLivingEnrollment(enrollment.status) &&
      this.membershipAllowsChanges()
    );
  }

  /** Bonificar el arancel (o quitarlo): la oficina, sobre inscripciones vivas, como el cambio de categoría. */
  protected canBonify(enrollment: Enrollment): boolean {
    return this.canChangeCategory(enrollment);
  }

  protected hasEnrollmentActions(member: Member, enrollment: Enrollment): boolean {
    return (
      this.canEnd(member, enrollment) ||
      this.canReviewEnrollment(enrollment) ||
      this.canChangeCategory(enrollment) ||
      this.canBonify(enrollment)
    );
  }

  protected hasMemberActions(member: Member): boolean {
    return this.canReview(member) || this.canRemove(member) || this.canEnroll(member);
  }

  /** El titular y el Admin gestionan los deportes de todos; cada socio con cuenta, los suyos. */
  private managesSports(member: Member): boolean {
    return this.mode() !== 'readonly' || (!!member.userId && member.userId === this.selfUserId());
  }

  private membershipAllowsChanges(): boolean {
    const status = this.membershipStatus();
    return status === 'Active' || status === 'Suspended';
  }
}
