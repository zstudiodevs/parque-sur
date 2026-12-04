/** Iniciales del usuario para el avatar ("" si no hay usuario). */
export function initialsOf(user: { firstName: string; lastName: string } | null): string {
  return user ? `${user.firstName[0] ?? ''}${user.lastName[0] ?? ''}`.toUpperCase() : '';
}

/** Un destino de la navegación principal (sidenav en tablet/desktop, barra inferior en móvil). */
export interface NavItem {
  label: string;
  /** Etiqueta para el rail de tablet y la barra inferior (poco espacio); si no, `label`. */
  shortLabel?: string;
  /** Nombre de un icono de Material Symbols (se rellena cuando el destino está activo). */
  icon: string;
  link: string;
  /** Solo activo si la URL coincide exactamente (p. ej. `/` y `/admin`, que son prefijo de otras rutas). */
  exact?: boolean;
}

/** Destinos de cualquier usuario con sesión. */
export const ACCOUNT_NAV: readonly NavItem[] = [
  { label: 'Inicio', icon: 'home', link: '/', exact: true },
  { label: 'Mi afiliación', shortLabel: 'Afiliación', icon: 'badge', link: '/membership' },
  { label: 'Mi perfil', shortLabel: 'Perfil', icon: 'account_circle', link: '/profile' },
];

/** Etiqueta accesible de un destino con un paso pendiente (el punto solo se ve). */
export function attentionLabel(item: NavItem): string {
  return `${item.label}: tienes un paso pendiente`;
}

/** Destinos de administración (Admin y Secretaría; "Personal", solo Admin: ver {@link officeNav}). */
export const ADMIN_NAV: readonly NavItem[] = [
  { label: 'Panel', icon: 'dashboard', link: '/admin', exact: true },
  { label: 'Afiliaciones', icon: 'how_to_reg', link: '/admin/memberships' },
  { label: 'Inscripciones', icon: 'sports', link: '/admin/enrollments' },
  { label: 'Cuotas', icon: 'payments', link: '/admin/debtors' },
  { label: 'Planes', icon: 'card_membership', link: '/admin/plans' },
  { label: 'Deportes', icon: 'sports_hockey', link: '/admin/sports' },
];

/** Solo Admin: quién tiene los roles de administración. */
export const STAFF_NAV_ITEM: NavItem = {
  label: 'Personal',
  icon: 'admin_panel_settings',
  link: '/admin/staff',
};

/** Destinos de la sección "Administración" según el rol (vacío si no es personal). */
export function officeNav(isStaff: boolean, isAdmin: boolean): NavItem[] {
  if (!isStaff) return [];
  return isAdmin ? [...ADMIN_NAV, STAFF_NAV_ITEM] : [...ADMIN_NAV];
}

/** Destinos de quien entrena alguna categoría (asignación vigente, no un rol). */
export const COACH_NAV: readonly NavItem[] = [
  { label: 'Mis categorías', shortLabel: 'Categorías', icon: 'sports_score', link: '/coach' },
];

/** Destinos de quien integra la subcomisión de algún deporte (asignación vigente, no un rol). */
export const COMMITTEE_NAV: readonly NavItem[] = [
  { label: 'Subcomisión', icon: 'groups', link: '/committee' },
];

/** Destinos de la sección de los deportes: los del entrenador y los de la subcomisión, según tenga cada asignación. */
export function sportsNav(isCoach: boolean, isCommittee: boolean): NavItem[] {
  return [...(isCoach ? COACH_NAV : []), ...(isCommittee ? COMMITTEE_NAV : [])];
}

/** Título de esa sección: lo que hace el usuario en los deportes. */
export function sportsNavTitle(isCoach: boolean, isCommittee: boolean): string {
  if (isCoach && isCommittee) return 'Deportes';
  return isCommittee ? 'Subcomisión' : 'Entrenador';
}

/** La barra inferior admite pocos destinos: con más, los primeros van a la vista y el resto a "Más". */
export const BOTTOM_BAR_SLOTS = 4;

/**
 * Destinos de la barra inferior en móvil, en el orden de trabajo: administración, deportes (entrenador y
 * subcomisión) y cuenta. Si no caben,
 * los primeros van a la vista y el resto a "Más".
 */
export function bottomBarItems(
  office: readonly NavItem[],
  sports: readonly NavItem[] = [],
): { main: NavItem[]; more: NavItem[] } {
  const all = [...office, ...sports, ...ACCOUNT_NAV];
  if (all.length <= BOTTOM_BAR_SLOTS + 1) return { main: all, more: [] };
  return { main: all.slice(0, BOTTOM_BAR_SLOTS - 1), more: all.slice(BOTTOM_BAR_SLOTS - 1) };
}
