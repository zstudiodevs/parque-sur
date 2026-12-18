import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { form } from '@angular/forms/signals';
import {
  freeTextRule,
  hasLink,
  hasMarkup,
  isPersonName,
  isPlace,
  labelRule,
  personNameRule,
  placeRule,
} from './safe-text';

describe('isPersonName', () => {
  it.each(['Juana', 'María José', 'García-López', 'D´Angelo', "O'Connor", 'Ma. Laura', ''])(
    'accepts %s',
    (value) => expect(isPersonName(value)).toBe(true),
  );

  it.each(['<b>Juana</b>', 'https://sitio.com', 'a@b.com', 'Juana 2', 'sitio.com/x'])(
    'rejects %s',
    (value) => expect(isPersonName(value)).toBe(false),
  );
});

describe('isPlace', () => {
  it.each(['Av.Mitre', '9 de Julio', 'Calle 12 e/ 3 y 4', '1° B', ''])('accepts %s', (value) =>
    expect(isPlace(value)).toBe(true),
  );

  it.each(['<b>Mitre</b>', 'https://sitio.com', 'a@b'])('rejects %s', (value) =>
    expect(isPlace(value)).toBe(false),
  );
});

describe('hasMarkup / hasLink', () => {
  it('tells tags from the less-than sign', () => {
    expect(hasMarkup('<a href=x>')).toBe(true);
    expect(hasMarkup('</p>')).toBe(true);
    expect(hasMarkup('menos de < 15')).toBe(false);
  });

  it('finds what a mail client turns into a link', () => {
    expect(hasLink('Torneo sitio.com')).toBe(true);
    expect(hasLink('www.sitio')).toBe(true);
    expect(hasLink('C.A.S.I. vs Dep. Morón')).toBe(false);
  });
});

describe('rules', () => {
  const build = (name: string, place: string, label: string, text: string) =>
    TestBed.runInInjectionContext(() =>
      form(signal({ name, place, label, text }), (path) => {
        personNameRule(path.name);
        placeRule(path.place);
        labelRule(path.label);
        freeTextRule(path.text);
      }),
    );

  it('accepts ordinary texts, and links only in free text', () => {
    const f = build('Juana', 'Av. Mitre', 'Torneo', 'Mapa: https://maps.test/x');

    expect(f().valid()).toBe(true);
  });

  it('reports each field with a message', () => {
    const f = build('<b>', '<b>', 'Torneo sitio.com', '<b>');

    expect(f.name().errors()[0]?.message).toBe('Usa solo letras');
    expect(f.place().errors()[0]?.message).toBe('Usa solo letras, números y puntuación');
    expect(f.label().errors()[0]?.message).toContain('Sin enlaces');
    expect(f.text().errors()[0]?.message).toBe('No uses etiquetas HTML');
  });
});
