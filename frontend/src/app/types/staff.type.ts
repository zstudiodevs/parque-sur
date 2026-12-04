import { Role, ROLES } from './auth.type';

/** Un usuario con algún rol de administración (`GET /api/Staff`). */
export interface StaffMember {
  userId: string;
  firstName: string;
  lastName: string;
  email: string;
  roles: Role[];
}

export interface AssignStaffRoleRequest {
  email: string;
  role: Role;
}

/** Nombre y qué puede hacer cada rol, para la pantalla "Personal". */
export const ROLE_INFO: Record<Role, { label: string; description: string }> = {
  [ROLES.admin]: {
    label: 'Administrador',
    description: 'Todo lo de la secretaría, el personal y los partidos y entrenamientos.',
  },
  [ROLES.secretary]: {
    label: 'Secretaría',
    description:
      'Afiliaciones, inscripciones, cuotas y pagos, entrenadores, planes, deportes y el panel.',
  },
};
