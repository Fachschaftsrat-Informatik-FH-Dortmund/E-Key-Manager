import { HttpErrorResponse } from '@angular/common/http';

import { fehlercode, fehlertext } from './fehler';

const antwort = (status: number, error?: unknown) => new HttpErrorResponse({ status, error });

describe('fehlertext', () => {
  it('erklärt einen widersprüchlichen Bestand und warnt vor der Auszahlung', () => {
    const fehler = antwort(409, { code: 'bestand_widerspruechlich', title: 'Ausleihe und E-Key passen nicht zusammen.' });

    expect(fehlertext(fehler)).toContain('kein Pfand auszahlen');
    expect(fehlercode(fehler)).toBe('bestand_widerspruechlich');
  });

  it('übernimmt sonst die Meldung des Backends, auch bei unbekannten Codes', () => {
    expect(fehlertext(antwort(409, { code: 'ekey_nicht_gesperrt', title: 'Der E-Key ist nicht gesperrt.' }))).toBe('Der E-Key ist nicht gesperrt.');
  });

  it('nennt bei ungültigen Eingaben jedes Feld', () => {
    const errors = { 'Student.Matrikelnummer': ['Die Matrikelnummer hat sieben Ziffern.'], 'Student.Vorname': ['Der Vorname fehlt.'] };

    expect(fehlertext(antwort(400, { code: 'bad_request', title: 'One or more validation errors occurred.', errors }))).toBe(
      'Die Matrikelnummer hat sieben Ziffern. Der Vorname fehlt.',
    );
  });

  it('liest Problem Details auch aus Textantworten', () => {
    expect(fehlertext(antwort(403, '{"code":"forbidden","title":"Forbidden"}'))).toContain('Berechtigung');
  });

  it.each([
    [0, 'nicht erreichbar'],
    [429, 'Zu viele Anfragen'],
    [502, 'nicht erreichbar'],
    [500, 'Fehler aufgetreten'],
  ])('kommt ohne Problem Details aus (%i)', (status, text) => {
    expect(fehlertext(antwort(status, '<html>nginx</html>'))).toContain(text);
  });
});
