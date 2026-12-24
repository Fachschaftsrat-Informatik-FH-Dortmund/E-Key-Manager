import { HttpErrorResponse } from '@angular/common/http';

/** Problem Details des Backends, bei ungültigen Eingaben mit Meldungen je Feld. */
interface Problem {
  title?: string | null;
  code?: string;
  errors?: Record<string, string[]>;
}

// Fachliche Fehler bringen eine lesbare Meldung mit. Hier steht nur, wo die Oberfläche mehr sagen muss.
const TEXTE: Record<string, string> = {
  student_hat_ausleihe: 'Zu dieser Matrikelnummer gibt es bereits eine offene Ausleihe. Pro Person gibt es nur einen E-Key.',
  student_weicht_ab: 'Zu dieser Matrikelnummer sind andere Daten gespeichert. Bitte Nummer und Name mit dem Ausweis vergleichen.',
  bestand_widerspruechlich:
    'Ausleihe und E-Key passen in der Datenbank nicht zusammen. Es wurde nichts gebucht. Bitte kein Pfand auszahlen und die FSR-IT informieren.',
  bad_request: 'Die Eingabe ist ungültig. Bitte die Angaben prüfen.',
  unauthenticated: 'Deine Sitzung ist abgelaufen. Bitte melde dich neu an.',
  forbidden: 'Dafür fehlt dir die Berechtigung.',
  not_found: 'Das wurde nicht gefunden.',
  internal_error: 'Im E-Key-Manager ist ein Fehler aufgetreten. Bitte neu laden und prüfen, ob der Vorgang gebucht ist.',
};

export function fehlercode(fehler: unknown): string | undefined {
  return problem(fehler)?.code;
}

/** Verständliche Meldung zu jedem Fehler eines API-Aufrufs. */
export function fehlertext(fehler: unknown): string {
  if (!(fehler instanceof HttpErrorResponse)) {
    return 'Ein unerwarteter Fehler ist aufgetreten.';
  }
  // Diese beiden kommen auch von nginx, dann ohne Problem Details.
  if (fehler.status === 429) {
    return 'Zu viele Anfragen in kurzer Zeit. Bitte einen Moment warten.';
  }
  if (fehler.status === 0 || (fehler.status >= 502 && fehler.status <= 504)) {
    return 'Der E-Key-Manager ist gerade nicht erreichbar. Bitte neu laden und prüfen, ob der Vorgang gebucht ist.';
  }
  const details = problem(fehler);
  const felder = Object.values(details?.errors ?? {}).flat();
  if (felder.length > 0) {
    return felder.join(' ');
  }
  return TEXTE[details?.code ?? ''] ?? details?.title ?? TEXTE['internal_error'];
}

function problem(fehler: unknown): Problem | undefined {
  const inhalt: unknown = fehler instanceof HttpErrorResponse ? fehler.error : undefined;
  if (typeof inhalt === 'object' && inhalt !== null) {
    return inhalt as Problem;
  }
  // Bei Antworten als Text, etwa dem Vertrag, bleibt auch der Fehler Text.
  if (typeof inhalt === 'string' && inhalt.startsWith('{')) {
    return JSON.parse(inhalt) as Problem;
  }
  return undefined;
}
