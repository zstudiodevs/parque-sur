import { ACCOUNT_NAV, ADMIN_NAV, bottomBarItems, COACH_NAV, initialsOf } from './nav-items';

describe('nav items', () => {
  it('fits every destination in the bottom bar when there are few', () => {
    const { main, more } = bottomBarItems(false);
    expect(main).toEqual([...ACCOUNT_NAV]);
    expect(more).toEqual([]);
  });

  it('puts the admin destinations first and the rest under "Más" for admins', () => {
    const { main, more } = bottomBarItems(true);
    expect(main.map((i) => i.label)).toEqual(['Panel', 'Afiliaciones', 'Inscripciones']);
    expect(more.map((i) => i.label)).toEqual([
      'Cuotas',
      'Planes',
      'Deportes',
      'Inicio',
      'Mi afiliación',
      'Mi perfil',
    ]);
    expect(main.length + more.length).toBe(ADMIN_NAV.length + ACCOUNT_NAV.length);
  });

  it('adds the coach destination before the account ones, still fitting for a coach', () => {
    const { main, more } = bottomBarItems(false, true);
    expect(main.map((i) => i.label)).toEqual([
      'Mis categorías',
      'Inicio',
      'Mi afiliación',
      'Mi perfil',
    ]);
    expect(more).toEqual([]);

    const admin = bottomBarItems(true, true);
    expect(admin.more.map((i) => i.label)).toContain(COACH_NAV[0].label);
  });

  it('builds the avatar initials', () => {
    expect(initialsOf({ firstName: 'ana', lastName: 'pérez' })).toBe('AP');
    expect(initialsOf(null)).toBe('');
  });
});
