import { EMAIL_WITH_DOMAIN, PASSWORD_RULES } from './validation';

describe('PASSWORD_RULES', () => {
  const failing = (password: string) =>
    PASSWORD_RULES.filter((rule) => !rule.test(password)).map((rule) => rule.id);

  it('accepts a password with every requirement', () => {
    expect(failing('Password123!')).toEqual([]);
  });

  it('treats ñ and accented letters as letters, not symbols', () => {
    expect(failing('Mañana2026')).toEqual(['symbol']);
    expect(failing('mañana_2026')).toEqual(['upper']);
    expect(failing('MAÑANA_2026')).toEqual(['lower']);
    expect(failing('Ñandú_2026')).toEqual([]);
  });

  it('counts the underscore and the space as symbols', () => {
    expect(failing('Juana_2026')).toEqual([]);
    expect(failing('Juana Pérez 2026')).toEqual([]);
  });

  it('reports what is missing', () => {
    expect(failing('Corta1!')).toEqual(['length']);
    expect(failing('SinNumero!!')).toEqual(['digit']);
  });
});

describe('EMAIL_WITH_DOMAIN', () => {
  it.each(['juana@gmail.com', 'juana.perez@parquesur.com.ar', 'j@mail.parquesur.org'])(
    'accepts %s',
    (email) => expect(EMAIL_WITH_DOMAIN.test(email)).toBe(true),
  );

  it.each([
    'juana@parquesur',
    'juana@parquesur.',
    'juana@parquesur.c',
    'juana@parquesur.123',
    'juana@.com',
  ])('rejects %s', (email) => expect(EMAIL_WITH_DOMAIN.test(email)).toBe(false));
});
