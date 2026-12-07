import {
  ACCOUNT_NAV,
  ADMIN_NAV,
  bottomBarItems,
  COACH_NAV,
  initialsOf,
  officeNav,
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
    const { main, more } = bottomBarItems([], true);
    expect(main.map((i) => i.label)).toEqual([
      'Mis categorías',
      'Inicio',
      'Mi afiliación',
      'Mi perfil',
    ]);
    expect(more).toEqual([]);

    const admin = bottomBarItems(officeNav(true, true), true);
    expect(admin.more.map((i) => i.label)).toContain(COACH_NAV[0].label);
  });

  it('builds the avatar initials', () => {
    expect(initialsOf({ firstName: 'ana', lastName: 'pérez' })).toBe('AP');
    expect(initialsOf(null)).toBe('');
  });
});
