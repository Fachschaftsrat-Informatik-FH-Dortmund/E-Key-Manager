import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { Ausleihe } from '../api/typen';
import { AusleihenComponent } from './ausleihen.component';

const ausleihe = (ausleihNr: number, ekeyId: string, vorname: string, matrikelnummer: number, ende: string | null = null) =>
  ({ ausleihNr, ekeyId, beginn: '2026-10-01T10:00:00Z', ende, student: { vorname, nachname: 'Beispiel', matrikelnummer, email: 'x@example.org' } }) as Ausleihe;
const erika = ausleihe(3, '12345', 'Erika', 1000001);
const max = ausleihe(2, 'ABCDEFGH1', 'Max', 1000002);
const frueher = ausleihe(1, '54321', 'Erika', 1000001, '2026-10-05T10:00:00Z');

describe('AusleihenComponent', () => {
  let fixture: ComponentFixture<AusleihenComponent>;
  let seite: HTMLElement;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    fixture = TestBed.createComponent(AusleihenComponent);
    seite = fixture.nativeElement;
    http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    laden(false, [erika, max]);
  });

  afterEach(() => {
    http.verify();
    document.getElementById('druck')?.remove();
  });

  function laden(alle: boolean, ausleihen: Ausleihe[]): void {
    http.expectOne(`/api/ausleihen?alle=${alle}`).flush(ausleihen);
    http.expectOne('/api/ekeys').flush([{ ekeyId: '12345', berechtigung: 'FSRF' }]);
    fixture.detectChanges();
  }

  const zeilen = () => Array.from(seite.querySelectorAll('tbody tr')).map((zeile) =>
      Array.from(zeile.querySelectorAll('td')).map((td) => td.textContent.trim()).join(' '));

  it('zeigt Name, Matrikelnummer, Berechtigung und Beginn', () => {
    expect(zeilen()[0]).toContain('12345 FSRF Erika Beispiel 1000001 01.10.2026');
    expect(seite.querySelector('a')!.getAttribute('href')).toBe('/ekeys/12345');
  });

  it('filtert im Browser nach mehreren Begriffen', () => {
    const feld = seite.querySelector<HTMLInputElement>('input[type=search]')!;
    feld.value = 'beispiel max';
    feld.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    expect(zeilen().length).toBe(1);
    expect(zeilen()[0]).toContain('Max');
  });

  it('zeigt als Verlauf auch die beendeten Ausleihen derselben Person', () => {
    seite.querySelector<HTMLButtonElement>('tbody button')!.click();
    laden(true, [erika, max, frueher]);

    expect(zeilen().length).toBe(2);
    expect(zeilen()[1]).toContain('05.10.2026 4 Tage');
  });

  it('druckt den Vertrag mit den gespeicherten Daten erneut', () => {
    Array.from(seite.querySelectorAll('button')).find((b) => b.textContent.includes('Vertrag'))!.click();

    const anfrage = http.expectOne('/api/vertrag');
    expect(anfrage.request.body).toEqual({ ekeyId: '12345', student: erika.student });
    anfrage.flush('<h1>Vertrag</h1>');
    expect(document.querySelector<HTMLIFrameElement>('#druck')!.srcdoc).toContain('Vertrag');
  });
});
