import {
  composePhoneNumber,
  formatPhoneNumber,
  splitPhoneNumber,
  validatePhoneParts,
  whatsAppUrl,
} from './phone';

describe('phone utils', () => {
  describe('composePhoneNumber', () => {
    it('adds the mobile 9 for Argentina', () => {
      expect(composePhoneNumber('AR', '11', '23456789')).toBe('+5491123456789');
      expect(composePhoneNumber('AR', '351', '1234567')).toBe('+5493511234567');
    });

    it('uses only the dial code for other countries', () => {
      expect(composePhoneNumber('UY', '', '94123456')).toBe('+59894123456');
      expect(composePhoneNumber('ES', '', '612345678')).toBe('+34612345678');
    });

    it('strips non-digit characters', () => {
      expect(composePhoneNumber('AR', ' 11 ', '2345-6789')).toBe('+5491123456789');
    });
  });

  describe('validatePhoneParts', () => {
    it('accepts valid Argentine numbers with 2, 3 and 4 digit area codes', () => {
      expect(validatePhoneParts('AR', '11', '23456789')).toBeNull();
      expect(validatePhoneParts('AR', '351', '1234567')).toBeNull();
      expect(validatePhoneParts('AR', '2966', '123456')).toBeNull();
    });

    it('rejects the leading 0 in the area code', () => {
      expect(validatePhoneParts('AR', '011', '23456789')).toEqual({ area: 'Sin el 0' });
    });

    it('detects the 15 prefix', () => {
      expect(validatePhoneParts('AR', '11', '1523456789')).toEqual({ number: 'Quita el 15' });
    });

    it('requires 10 national digits in Argentina', () => {
      expect(validatePhoneParts('AR', '11', '2345678')).toEqual({ number: 'Falta 1 dígito' });
      expect(validatePhoneParts('AR', '11', '234567890')).toEqual({ number: 'Sobra 1 dígito' });
      expect(validatePhoneParts('AR', '11', '23456')).toEqual({ number: 'Faltan 3 dígitos' });
    });

    it('requires the area code where the country needs it', () => {
      expect(validatePhoneParts('AR', '', '23456789')).toEqual({ area: 'Requerido' });
      expect(validatePhoneParts('UY', '', '94123456')).toBeNull();
    });

    it('rejects non numeric input', () => {
      expect(validatePhoneParts('AR', '1a', '23456789')).toEqual({ area: 'Solo números' });
      expect(validatePhoneParts('UY', '', '9412-3456')).toEqual({ number: 'Solo números' });
    });

    it('leaves empty numbers to the required validator', () => {
      expect(validatePhoneParts('AR', '11', '')).toBeNull();
    });
  });

  describe('splitPhoneNumber', () => {
    it('splits Argentine mobile numbers, dropping the 9', () => {
      expect(splitPhoneNumber('+5491123456789')).toEqual({
        country: 'AR',
        area: '11',
        number: '23456789',
      });
      expect(splitPhoneNumber('+5493511234567')).toEqual({
        country: 'AR',
        area: '351',
        number: '1234567',
      });
    });

    it('recomposes to the same number', () => {
      for (const phone of ['+5492966123456', '+59894123456', '+12025550123', '+34612345678']) {
        const { country, area, number } = splitPhoneNumber(phone);
        expect(composePhoneNumber(country, area, number)).toBe(phone);
      }
    });

    it('prefers the longest dial code and leaves the area empty when optional', () => {
      expect(splitPhoneNumber('+59894123456')).toEqual({
        country: 'UY',
        area: '',
        number: '94123456',
      });
    });

    it('falls back to the default country for unknown prefixes', () => {
      expect(splitPhoneNumber('+4915112345678')).toEqual({
        country: 'AR',
        area: '',
        number: '4915112345678',
      });
    });
  });
});

describe('formatPhoneNumber', () => {
  it('groups an Argentine mobile number', () => {
    expect(formatPhoneNumber('+5491123456789')).toBe('+54 9 11 2345-6789');
    expect(formatPhoneNumber('+5493414567890')).toBe('+54 9 341 456-7890');
  });

  it('formats other known countries and keeps unknown prefixes', () => {
    expect(formatPhoneNumber('+59899123456')).toBe('+598 9912-3456');
    expect(formatPhoneNumber('+4915112345678')).toBe('+4915112345678');
  });
});

describe('whatsAppUrl', () => {
  it('uses the international number without symbols', () => {
    expect(whatsAppUrl('+5491123456789')).toBe('https://wa.me/5491123456789');
  });

  it('carries the message already written', () => {
    expect(whatsAppUrl('+5491123456789', 'Hola, Juana.\n¿$ 1.000?')).toBe(
      'https://wa.me/5491123456789?text=Hola%2C%20Juana.%0A%C2%BF%24%201.000%3F',
    );
  });
});
