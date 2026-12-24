import { AbstractControl, ValidationErrors } from '@angular/forms';

/** Wie im Backend: neun Zeichen oder fünf Ziffern. */
const EKEY_ID = /^(?:[^\s,/]{9}|[0-9]{5})$/;

/** Mehrere IDs mit Komma, Leerzeichen oder Zeilenumbruch getrennt, ohne Doppelte. */
export function ekeyIds(eingabe: string): string[] {
  return [...new Set(eingabe.split(/[\s,]+/).filter(Boolean))];
}

export function ekeyIdsGueltig(feld: AbstractControl<string>): ValidationErrors | null {
  const ids = ekeyIds(feld.value);
  const ungueltig = ids.filter((id) => !EKEY_ID.test(id));
  if (ids.length === 0) {
    return { required: true };
  }
  return ungueltig.length > 0 ? { ekeyIds: ungueltig } : null;
}
