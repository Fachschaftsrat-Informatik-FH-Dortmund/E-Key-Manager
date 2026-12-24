import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Type, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { NgbActiveModal } from '@ng-bootstrap/ng-bootstrap';

import { AnmeldungService } from '../anmeldung/anmeldung.service';
import { Ekey, Ich } from '../api/typen';
import { BestaetigenService } from '../gemeinsam/bestaetigen.component';
import { MeldungenService } from '../meldungen/meldungen.service';
import { EkeyBearbeitenComponent } from './ekey-bearbeiten.component';
import { EkeyComponent } from './ekey.component';
import { EkeysAnlegenComponent } from './ekeys-anlegen.component';
import { EkeysEntsperrenComponent } from './ekeys-entsperren.component';
import { EkeysComponent } from './ekeys.component';

const ekey: Ekey = { ekeyId: 'ABC?EFGH1', besitzer: 'FSR', zustand: 'funktioniert', berechtigung: 'STUD', notiz: 'alt' };

describe('E-Keys verwalten', () => {
  const benutzer = signal<Ich | null>(null);
  const dialog = { close: vi.fn(), dismiss: vi.fn() };
  let http: HttpTestingController;

  beforeEach(() => {
    vi.clearAllMocks();
    benutzer.set({ name: 'Ada Test', admin: true });
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: NgbActiveModal, useValue: dialog },
        { provide: AnmeldungService, useValue: { benutzer } },
        { provide: BestaetigenService, useValue: { fragen: () => Promise.resolve(true) } },
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  function erstellen<T>(typ: Type<T>): ComponentFixture<T> & { seite: HTMLElement } {
    const fixture = TestBed.createComponent(typ);
    return Object.assign(fixture, { seite: fixture.nativeElement as HTMLElement });
  }

  function eingeben(fixture: ComponentFixture<unknown>, id: string, wert: string): void {
    const feld = (fixture.nativeElement as HTMLElement).querySelector<HTMLTextAreaElement>(`#${id}`)!;
    feld.value = wert;
    feld.dispatchEvent(new Event('input'));
    fixture.detectChanges();
  }

  const knoepfe = (seite: HTMLElement) => Array.from(seite.querySelectorAll('button')).map((b) => b.textContent.trim()).filter(Boolean);
  const klicken = (seite: HTMLElement, text: string) =>
    Array.from(seite.querySelectorAll('button')).find((b) => b.textContent.trim() === text)!.click();

  it('legt zwei neunstellige E-Keys nacheinander an und lässt nur den gescheiterten stehen', () => {
    const fixture = erstellen(EkeysAnlegenComponent);
    fixture.detectChanges();
    eingeben(fixture, 'ids', 'ABCDEFGH1,ABCDEFGH2');
    klicken(fixture.seite, 'Anlegen');

    const erste = http.expectOne('/api/ekeys');
    expect(erste.request.body).toEqual({ ekeyId: 'ABCDEFGH1', berechtigung: 'STUD', zustand: 'funktioniert', notiz: null });
    erste.flush(ekey);
    http.expectOne('/api/ekeys').flush({ code: 'ekey_vorhanden', title: 'Diesen E-Key gibt es bereits.' }, { status: 409, statusText: 'Conflict' });
    fixture.detectChanges();

    expect(TestBed.inject(MeldungenService).aktuelle()).toEqual([{ art: 'success', titel: 'E-Keys angelegt', text: 'ABCDEFGH1' }]);
    expect(fixture.seite.querySelector('[role=alert]')!.textContent).toContain('ABCDEFGH2: Diesen E-Key gibt es bereits.');
    expect(fixture.seite.querySelector<HTMLTextAreaElement>('#ids')!.value).toBe('ABCDEFGH2');
    expect(dialog.close).not.toHaveBeenCalled();
  });

  it('nennt ungültige IDs, bevor etwas gesendet wird', () => {
    const fixture = erstellen(EkeysAnlegenComponent);
    fixture.detectChanges();
    eingeben(fixture, 'ids', 'ABCDEFGH1,1234');

    expect(fixture.seite.textContent).toContain('Ungültig: 1234.');
    expect(fixture.seite.querySelector<HTMLButtonElement>('button[type=submit]')!.disabled).toBe(true);
  });

  it('entsperrt mehrere E-Keys', () => {
    const fixture = erstellen(EkeysEntsperrenComponent);
    fixture.detectChanges();
    eingeben(fixture, 'ids', '12345 23456');
    eingeben(fixture, 'notiz', 'geprüft');
    klicken(fixture.seite, 'Entsperren');

    http.expectOne('/api/ekeys/12345/entsperren').flush(ekey);
    const zweite = http.expectOne('/api/ekeys/23456/entsperren');
    expect(zweite.request.body).toEqual({ notiz: 'geprüft' });
    zweite.flush(ekey);

    expect(dialog.close).toHaveBeenCalledTimes(1);
  });

  it('bearbeitet Berechtigung und Notiz', () => {
    const fixture = erstellen(EkeyBearbeitenComponent);
    fixture.componentInstance.oeffnen(ekey);
    fixture.detectChanges();
    eingeben(fixture, 'notiz', '');
    klicken(fixture.seite, 'Speichern');

    const anfrage = http.expectOne('/api/ekeys/ABC%3FEFGH1');
    expect(anfrage.request.method).toBe('PUT');
    expect(anfrage.request.body).toEqual({ berechtigung: 'STUD', notiz: null });
    anfrage.flush(ekey);
    expect(dialog.close).toHaveBeenCalledTimes(1);
  });

  it('zeigt die Verwaltung in der Liste nur Admins', () => {
    const fixture = erstellen(EkeysComponent);
    http.expectOne('/api/ekeys').flush([ekey]);
    fixture.detectChanges();
    expect(knoepfe(fixture.seite)).toEqual(['E-Keys entsperren', 'E-Keys anlegen']);

    benutzer.set({ name: 'Theo Test', admin: false });
    fixture.detectChanges();
    expect(fixture.seite.querySelectorAll('button').length).toBe(0);
    expect(fixture.seite.textContent).toContain('ABC?EFGH1');
  });

  describe('Seite eines E-Keys', () => {
    function seiteLaden(stand: Partial<Ekey>, ausleihen: object[] = []) {
      const fixture = erstellen(EkeyComponent);
      fixture.componentRef.setInput('ekeyId', '12345');
      fixture.detectChanges();
      http.expectOne('/api/ekeys/12345').flush({
        ekey: { ...ekey, ekeyId: '12345', ...stand },
        ausleihen,
        vorgaenge: [{ zeit: '2026-12-24T10:00:00Z', art: 'gesperrt_zurueckgenommen', ausleihNr: null, benutzerName: 'Ada Test' }],
      });
      fixture.detectChanges();
      return fixture;
    }

    it('zeigt frühere Ausleihen und das Protokoll', () => {
      const { seite } = seiteLaden({}, [
        { ausleihNr: 1, beginn: '2026-10-01T10:00:00Z', ende: null, student: { vorname: 'Erika', nachname: 'Beispiel', matrikelnummer: 1000001 } },
      ]);

      expect(seite.textContent).toContain('Erika Beispiel');
      expect(seite.textContent).toContain('Gesperrt zurückgenommen');
      expect(knoepfe(seite)).not.toContain('Löschen');
    });

    it.each<[string, boolean, Partial<Ekey>, string[]]>([
      ['Admin, im Bestand', true, {}, ['Bearbeiten', 'Sperren', 'Löschen']],
      ['Admin, gesperrt im Bestand', true, { zustand: 'gesperrt' }, ['Bearbeiten', 'Entsperren', 'Löschen']],
      ['Admin, gesperrt außer Haus', true, { zustand: 'gesperrt', besitzer: 'verloren' }, ['Bearbeiten', 'Zurücknehmen', 'Löschen']],
      ['Ausgabe, im Bestand', false, {}, ['Sperren']],
      ['Ausgabe, gesperrt', false, { zustand: 'gesperrt' }, []],
    ])('bietet passende Aktionen: %s', (_name, admin, stand, erwartet) => {
      benutzer.set({ name: 'Test', admin });

      expect(knoepfe(seiteLaden(stand).seite)).toEqual(erwartet);
    });

    it('sperrt nach Rückfrage und lädt neu', async () => {
      const fixture = seiteLaden({});
      klicken(fixture.seite, 'Sperren');
      await fixture.whenStable();

      http.expectOne('/api/ekeys/12345/sperren').flush(ekey);
      http.expectOne('/api/ekeys/12345').flush({ ekey: { ...ekey, zustand: 'gesperrt' }, ausleihen: [], vorgaenge: [] });
    });
  });
});
