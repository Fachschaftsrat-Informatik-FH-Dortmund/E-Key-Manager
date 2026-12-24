import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { AnmeldungService } from '../anmeldung/anmeldung.service';
import { Ausleihe, Ekey, Ich } from '../api/typen';
import { BestaetigenService } from '../gemeinsam/bestaetigen.component';
import { MeldungenService } from '../meldungen/meldungen.service';
import { RueckgabeComponent } from './rueckgabe.component';

const ekey: Ekey = { ekeyId: '12345', besitzer: 'Student', zustand: 'funktioniert', berechtigung: 'STUD' };
const ausleihe: Ausleihe = {
  ausleihNr: 7, ekeyId: '12345', beginn: '2026-10-01T10:00:00Z', ende: null, pfand: 25, notiz: null, letzteRueckmeldung: null,
  hatStudienbescheinigung: true, student: { matrikelnummer: 1234567, vorname: 'Erika', nachname: 'Beispiel', email: 'e@example.org' },
};

describe('RueckgabeComponent', () => {
  const benutzer = signal<Ich | null>(null);
  let bestaetigt: boolean;
  let fixture: ComponentFixture<RueckgabeComponent>;
  let seite: HTMLElement;
  let http: HttpTestingController;

  beforeEach(() => {
    bestaetigt = true;
    benutzer.set({ name: 'Theo Test', admin: false });
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: AnmeldungService, useValue: { benutzer } },
        { provide: BestaetigenService, useValue: { fragen: () => Promise.resolve(bestaetigt) } },
      ],
    });
    fixture = TestBed.createComponent(RueckgabeComponent);
    seite = fixture.nativeElement;
    http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  const letzteMeldung = () => TestBed.inject(MeldungenService).aktuelle().at(-1);
  const knopf = (text: string) => Array.from(seite.querySelectorAll('button')).find((b) => b.textContent.includes(text));

  function suchen(begriff: string): void {
    const feld = seite.querySelector('input')!;
    feld.value = begriff;
    feld.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    knopf('Suchen')!.click();
  }

  function antworten(url: string, antwort: object, status = 200) {
    const anfrage = http.expectOne(url);
    anfrage.flush(antwort, { status, statusText: 'Test' });
    fixture.detectChanges();
    return anfrage.request;
  }

  it('findet die Ausleihe zum E-Key und nennt das Pfand', () => {
    suchen(' 12345 ');
    antworten('/api/ekeys/12345', { ekey, ausleihen: [ausleihe, { ...ausleihe, ausleihNr: 3, ende: '2026-01-01T00:00:00Z' }], vorgaenge: [] });
    expect(seite.querySelectorAll('section').length).toBe(1);
    expect(seite.textContent).toContain('Erika Beispiel');

    knopf('Rückgabe abschließen')!.click();
    antworten('/api/ausleihen/7/rueckgabe', { ...ausleihe, ende: '2026-12-24T00:00:00Z' });

    expect(letzteMeldung()).toEqual({ art: 'success', titel: 'Rückgabe gebucht', text: 'E-Key 12345: bitte 25 € Pfand auszahlen.' });
  });

  it.each([
    ['1234567', { matrikelnummer: 1234567 }],
    ['erika.beispiel001@stud.fh-dortmund.de', { emails: ['erika.beispiel001@stud.fh-dortmund.de'] }],
  ])('sucht %s ohne Personendaten in der URL', (begriff, body) => {
    suchen(begriff);

    expect(antworten('/api/ausleihen/suche', [ausleihe]).body).toEqual(body);
    expect(seite.textContent).toContain('Erika Beispiel');
  });

  it('meldet, wenn es keine offene Ausleihe gibt', () => {
    suchen('1234567');
    antworten('/api/ausleihen/suche', []);

    expect(letzteMeldung()?.text).toContain('keine offene Ausleihe');
  });

  it('nennt bei widersprüchlichem Bestand kein Pfand zur Auszahlung', () => {
    suchen('1234567');
    antworten('/api/ausleihen/suche', [ausleihe]);
    knopf('Rückgabe abschließen')!.click();
    antworten('/api/ausleihen/7/rueckgabe', { code: 'bestand_widerspruechlich' }, 409);

    expect(letzteMeldung()?.art).toBe('danger');
    expect(letzteMeldung()?.text).toContain('kein Pfand auszahlen');
  });

  it('sperrt nur nach Bestätigung', async () => {
    suchen('1234567');
    antworten('/api/ausleihen/suche', [ausleihe]);
    bestaetigt = false;
    knopf('sperren')!.click();
    await fixture.whenStable();
    http.expectNone('/api/ekeys/12345/sperren');

    bestaetigt = true;
    knopf('sperren')!.click();
    await fixture.whenStable();
    antworten('/api/ekeys/12345/sperren', { ...ekey, zustand: 'gesperrt', besitzer: 'verloren' });

    expect(letzteMeldung()?.titel).toBe('E-Key gesperrt');
  });

  it('lässt gesperrte E-Keys nur von Admins zurücknehmen und warnt vor der Auszahlung', () => {
    suchen('12345');
    antworten('/api/ekeys/12345', { ekey: { ...ekey, besitzer: 'verloren', zustand: 'gesperrt' }, ausleihen: [], vorgaenge: [] });
    expect(seite.textContent).toContain('kein Pfand ausgezahlt');
    expect(knopf('zurücknehmen')).toBeUndefined();

    benutzer.set({ name: 'Ada Test', admin: true });
    fixture.detectChanges();
    knopf('zurücknehmen')!.click();
    antworten('/api/ekeys/12345/zuruecknehmen', { ...ekey, zustand: 'gesperrt', besitzer: 'FSR' });

    expect(letzteMeldung()?.titel).toBe('E-Key zurückgenommen');
  });
});
