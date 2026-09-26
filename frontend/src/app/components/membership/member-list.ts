import { Component, computed, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { Member, MembershipStatus } from '../../types/membership.type';
import {
  ageFrom,
  formatMemberNumber,
  isLivingMember,
  isLivingMembership,
  MEMBER_STATUS,
} from '../../utils/membership';

/**
 * Miembros de una afiliación. `mode`:
 * - `holder`: el titular puede quitar miembros (no a sí mismo).
 * - `admin`: además aprueba/rechaza los agregados a una afiliación activa.
 * - `readonly`: solo lectura (p. ej. un miembro que no es el titular).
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

  readonly remove = output<Member>();
  readonly approve = output<Member>();
  readonly reject = output<Member>();

  protected readonly memberStatus = MEMBER_STATUS;
  protected readonly formatMemberNumber = formatMemberNumber;
  protected readonly ageFrom = ageFrom;
  protected readonly isLivingMember = isLivingMember;

  /** Los vivos primero (el titular encabeza); después, los que ya no están. */
  protected readonly sorted = computed(() => {
    const members = this.members();
    return [...members.filter((m) => isLivingMember(m.status)), ...members.filter((m) => !isLivingMember(m.status))];
  });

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
    return this.mode() === 'admin' && member.status === 'Pending' && this.membershipStatus() === 'Active';
  }
}
