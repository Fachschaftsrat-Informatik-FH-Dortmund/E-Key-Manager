// Typen der API, Quelle ist backend/openapi.json.

export type Besitzer = 'FSR' | 'Student' | 'verloren';
export type Zustand = 'funktioniert' | 'defekt' | 'gesperrt';
export type Berechtigung = 'STUD' | 'FSRF' | 'FSR';
export type VorgangArt =
  | 'ausleihe'
  | 'rueckgabe'
  | 'sperrung'
  | 'entsperrung'
  | 'gesperrt_zurueckgenommen'
  | 'ekey_angelegt'
  | 'ekey_geaendert'
  | 'ekey_geloescht'
  | 'student_geaendert';

export interface Ich {
  name: string | null;
  admin: boolean;
}

export interface Ekey {
  ekeyId: string;
  besitzer: Besitzer;
  zustand: Zustand;
  berechtigung: Berechtigung;
  notiz?: string | null;
}

export interface Student {
  matrikelnummer: number;
  vorname: string;
  nachname: string;
  email: string;
}

/** E-Key, Pfand und Student können bei Altdaten fehlen. */
export interface Ausleihe {
  ausleihNr: number;
  ekeyId: string | null;
  beginn: string;
  ende: string | null;
  pfand: number | null;
  notiz: string | null;
  letzteRueckmeldung: string | null;
  hatStudienbescheinigung: boolean | null;
  student: Student | null;
}

export interface Vorgang {
  zeit: string;
  art: VorgangArt;
  ausleihNr: number | null;
  benutzerName: string;
}

export interface EkeyMitVerlauf {
  ekey: Ekey;
  ausleihen: Ausleihe[];
  vorgaenge: Vorgang[];
}

export interface NeuerEkey {
  ekeyId: string;
  berechtigung: Berechtigung;
  zustand?: Zustand;
  notiz?: string | null;
}

export interface EkeyAenderung {
  berechtigung: Berechtigung;
  /** Ersetzt die bisherige Notiz, ohne Angabe wird sie gelöscht. */
  notiz?: string | null;
}

export interface NeueAusleihe {
  ekeyId: string;
  student: Student;
  hatStudienbescheinigung: boolean;
  notiz?: string | null;
  /** Nötig, wenn zur Matrikelnummer andere Daten gespeichert sind (`student_weicht_ab`). */
  stammdatenErsetzen?: boolean;
}

export interface Suche {
  matrikelnummer?: number;
  emails?: string[];
  /** Auch beendete Ausleihen. */
  alle?: boolean;
}

export interface Vertragsdaten {
  ekeyId: string;
  student: Student;
}
