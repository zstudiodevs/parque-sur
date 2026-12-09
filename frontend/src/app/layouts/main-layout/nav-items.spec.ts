import {
  ACCOUNT_NAV,
  ADMIN_NAV,
  bottomBarItems,
  COACH_NAV,
  COMMITTEE_NAV,
  initialsOf,
  officeNav,
  sportsNav,
  sportsNavTitle,
  STAFF_NAV_ITEM,
} from './nav-items';

describe('nav items', () => {
  it('fits every destination in the bottom bar when there are few', () => {
    const { main, more } = bottomBarItems([]);
    expect(main).toEqual([...ACCOUNT_NAV]);
    expect(more).toEqual([]);
  });

  it('gives the office destinations to staff and "Personal" only to admins', () => {
    expect(officeNav(false, false)).toEqual([]);
    expect(officeNav(true, false)).toEqual([...ADMIN_NAV]);
    expect(officeNav(true, true)).toEqual([...ADMIN_NAV, STAFF_NAV_ITEM]);
    expect(STAFF_NAV_ITEM.link).toBe('/admin/staff');
  });

  it('puts the admin destinations first and the rest under "Más" for admins', () => {
    const { main, more } = bottomBarItems(officeNav(true, true));
    expect(main.map((i) => i.label)).toEqual(['Panel', 'Afiliaciones', 'Inscripciones']);
    expect(more.map((i) => i.label)).toEqual([
      'Cuotas',
      'Planes',
      'Deportes',
      'Personal',
      'Inicio',
      'Mi afiliación',
      'Mi perfil',
    ]);
  });

  it('leaves "Personal" out of the bottom bar for the secretary', () => {
    const { main, more } = bottomBarItems(officeNav(true, false));
    expect([...main, ...more].map((i) => i.label)).not.toContain('Personal');
    expect(main.length + more.length).toBe(ADMIN_NAV.length + ACCOUNT_NAV.length);
  });

  it('adds the coach destination before the account ones, still fitting for a coach', () => {
    const { main, more } = bottomBarItems([], COACH_NAV);
    expect(main.map((i) => i.label)).toEqual([
      'Mis categorías',
      'Inicio',
      'Mi afiliación',
      'Mi perfil',
    ]);
    expect(more).toEqual([]);

    const admin = bottomBarItems(officeNav(true, true), COACH_NAV);
    expect(admin.more.map((i) => i.label)).toContain(COACH_NAV[0].label);
  });

  it('groups the coach and committee destinations under a title for what the user does', () => {
    expect(sportsNav(false, false)).toEqual([]);
    expect(sportsNav(true, true)).toEqual([...COACH_NAV, ...COMMITTEE_NAV]);
    expect(COMMITTEE_NAV[0].link).toBe('/committee');
    expect(sportsNavTitle(true, false)).toBe('Entrenador');
    expect(sportsNavTitle(false, true)).toBe('Subcomisión');
    expect(sportsNavTitle(true, true)).toBe('Deportes');
  });

  it('builds the avatar initials', () => {
    expect(initialsOf({ firstName: 'ana', lastName: 'pérez' })).toBe('AP');
    expect(initialsOf(null)).toBe('');
  });
});
