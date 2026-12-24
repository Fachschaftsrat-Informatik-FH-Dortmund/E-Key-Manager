import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';

import { Ausleihe, Ekey, Student } from '../api/typen';
import { MeldungenService } from '../meldungen/meldungen.service';
import { AusleiheComponent } from './ausleihe.component';

const student: Student = { matrikelnummer: 1234567, vorname: 'Erika', nachname: 'Beispiel', email: 'erika.beispiel001@stud.fh-dortmund.de' };
const ekey: Ekey = { ekeyId: '12345', besitzer: 'FSR', zustand: 'funktioniert', berechtigung: 'STUD' };
const ausleihe = { ausleihNr: 1, ekeyId: '54321', ende: null, pfand: 25, student } as Ausleihe;

describe('AusleiheComponent', () => {
  let fixture: ComponentFixture<AusleiheComponent>;
  let seite: HTMLElement;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    fixture = TestBed.createComponent(AusleiheComponent);
    seite = fixture.nativeElement;
    http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
  });

  afterEach(() => {
    http.verify();
    document.getElementById('druck')?.remove();
  });

  const letzteMeldung = () => TestBed.inject(MeldungenService).aktuelle().at(-1);

  function eingeben(id: string, wert: string): void {
    const feld = seite.querySelector<HTMLInputElement>(`#${id}`)!;
    feld.value = wert;
    feld.dispatchEvent(new Event('input'));
    fixture.detectChanges();
  }

  function klicken(text: string): void {
    Array.from(seite.querySelectorAll('button')).find((b) => b.textContent.includes(text))!.click();
    fixture.detectChanges();
  }

  function antworten(url: string, antwort: object | string, status = 200) {
    const anfrage = http.expectOne(url);
    anfrage.flush(antwort, { status, statusText: 'Test' });
    fixture.detectChanges();
    return anfrage.request;
  }

  function personEingeben(bisherige: Ausleihe[] = []) {
    eingeben('vorname', ' Erika ');
    eingeben('nachname', 'Beispiel');
    eingeben('email', 'erika.beispiel001');
    eingeben('matrikelnummer', '1234567');
    klicken('Weiter');
    return antworten('/api/ausleihen/suche', bisherige);
  }

  function ekeyEingeben(stand: Partial<Ekey> = {}): void {
    eingeben('ekeyId', '12345');
    klicken('Vertrag drucken');
    antworten('/api/ekeys/12345', { ekey: { ...ekey, ...stand }, ausleihen: [], vorgaenge: [] });
  }

  it('druckt den Vertrag und bucht danach', () => {
    const navigieren = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    expect(personEingeben().body).toEqual({ matrikelnummer: 1234567, alle: true });
    ekeyEingeben();
    expect(antworten('/api/vertrag', '<h1>Vertrag</h1>').body).toEqual({ ekeyId: '12345', student });
    expect(document.querySelector<HTMLIFrameElement>('#druck')!.srcdoc).toBe('<h1>Vertrag</h1>');

    klicken('Ausleihe buchen');

    expect(antworten('/api/ausleihen', { ...ausleihe, ekeyId: '12345' }, 201).body).toEqual({
      ekeyId: '12345', student, hatStudienbescheinigung: true, notiz: null, stammdatenErsetzen: false,
    });
    expect(letzteMeldung()).toEqual({ art: 'success', titel: 'Ausleihe gebucht', text: 'E-Key 12345, 25 € Pfand' });
    expect(navigieren).toHaveBeenCalledWith('/');
  });

  it('lehnt ab, wer schon einen E-Key hat', () => {
    personEingeben([ausleihe]);

    expect(letzteMeldung()?.text).toContain('54321');
    expect(seite.querySelector('#matrikelnummer')).not.toBeNull();
  });

  it.each<[Partial<Ekey>, string]>([
    [{ zustand: 'gesperrt' }, 'gesperrt'],
    [{ zustand: 'defekt' }, 'defekt'],
    [{ besitzer: 'Student' }, 'bereits ausgeliehen'],
    [{ besitzer: 'verloren' }, 'verloren'],
  ])('druckt keinen Vertrag für einen E-Key mit %o', (stand, text) => {
    personEingeben();
    ekeyEingeben(stand);

    expect(letzteMeldung()?.text).toContain(text);
    expect(seite.querySelector('#ekeyId')).not.toBeNull();
  });

  it('warnt vor einem E-Key mit höheren Rechten', () => {
    personEingeben();
    ekeyEingeben({ berechtigung: 'FSR' });
    antworten('/api/vertrag', '');

    expect(seite.textContent).toContain('höhere Rechte');
  });

  it('ersetzt abweichende Daten nur nach Rückfrage und zeigt die gespeicherten', () => {
    personEingeben([{ ...ausleihe, ende: '2026-01-01T00:00:00Z', student: { ...student, nachname: 'Vorher' } }]);
    ekeyEingeben();
    antworten('/api/vertrag', '');
    klicken('Ausleihe buchen');
    antworten('/api/ausleihen', { code: 'student_weicht_ab' }, 409);
    expect(seite.querySelector('[role=alert]')!.textContent).toContain('Erika Vorher');

    klicken('Daten ersetzen und ausleihen');

    expect(antworten('/api/ausleihen', { ...ausleihe, ekeyId: '12345' }, 201).body.stammdatenErsetzen).toBe(true);
  });

  it('bleibt nach einem Fehler beim Buchen auf der Seite', () => {
    const navigieren = vi.spyOn(TestBed.inject(Router), 'navigateByUrl');
    personEingeben();
    ekeyEingeben();
    antworten('/api/vertrag', '');
    klicken('Ausleihe buchen');
    antworten('/api/ausleihen', { code: 'ekey_nicht_beim_fsr', title: 'Der E-Key ist nicht beim Fachschaftsrat.' }, 409);

    expect(letzteMeldung()).toEqual({ art: 'danger', titel: 'Ausleihe nicht gebucht', text: 'Der E-Key ist nicht beim Fachschaftsrat.' });
    expect(navigieren).not.toHaveBeenCalled();
  });
});
