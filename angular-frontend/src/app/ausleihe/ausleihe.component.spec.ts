import { provideHttpClient, withXhr } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ReactiveFormsModule } from '@angular/forms';
import { Router, provideRouter } from '@angular/router';

import { MeldungenService } from '../meldungen/meldungen.service';
import { AusleiheComponent } from './ausleihe.component';

describe('AusleiheComponent', () => {
  let fixture: ComponentFixture<AusleiheComponent>;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      declarations: [AusleiheComponent],
      imports: [ReactiveFormsModule],
      providers: [provideHttpClient(withXhr()), provideHttpClientTesting(), provideRouter([])],
    });
    fixture = TestBed.createComponent(AusleiheComponent);
    http = TestBed.inject(HttpTestingController);
    spyOn(window, 'open');
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  const texte = () => TestBed.inject(MeldungenService).aktuelle().map((m) => `${m.art}: ${m.titel ?? ''} ${m.text}`);

  function eingeben(feld: string, wert: string): void {
    const input = (fixture.nativeElement as HTMLElement).querySelector<HTMLInputElement>(`[formControlName=${feld}]`)!;
    input.value = wert;
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
  }

  function absenden(): void {
    (fixture.nativeElement as HTMLElement).querySelector<HTMLButtonElement>('button[type=submit]')!.click();
  }

  function studentAbsenden(): void {
    eingeben('vorname', 'Erika');
    eingeben('nachname', 'Beispiel');
    eingeben('email', 'erika.beispiel001');
    eingeben('matrnr', '1234567');
    absenden();
  }

  function ekeyAbsenden(ekey: object[]): void {
    studentAbsenden();
    http.expectOne((r) => r.url.endsWith('/ausleihen?matrnr=1234567')).flush([]);
    fixture.detectChanges();
    eingeben('ekeyid', '12345');
    absenden();
    http.expectOne((r) => r.url.endsWith('/ekeys/12345')).flush(ekey);
    fixture.detectChanges();
  }

  it('lehnt ab, wer schon einen E-Key hat', () => {
    studentAbsenden();
    http.expectOne((r) => r.url.endsWith('/ausleihen?matrnr=1234567')).flush([{ matrnr: 1234567, ekeyid: '54321' }]);

    expect(texte()).toEqual(['danger: Ausleihe existiert bereits 1234567 besitzt bereits 54321']);
    expect(fixture.componentInstance.step).toBe(0);
  });

  it('lehnt einen gesperrten E-Key ab', () => {
    ekeyAbsenden([{ ekeyid: '12345', besitzer: 'FSR', zustand: 'gesperrt', berechtigung: 'STUD' }]);

    expect(texte()).toEqual(['danger: Ungültiger Zustand E-Key ist gesperrt']);
    expect(fixture.componentInstance.step).toBe(1);
  });

  it('bucht auch für bereits bekannte Studierende und bleibt bei einem Fehler stehen', () => {
    const navigieren = spyOn(TestBed.inject(Router), 'navigateByUrl');
    ekeyAbsenden([{ ekeyid: '12345', besitzer: 'FSR', zustand: 'funktioniert', berechtigung: 'STUD' }]);
    absenden();

    const student = http.expectOne((r) => r.url.endsWith('/studenten'));
    expect(student.request.body.email).toBe('erika.beispiel001@stud.fh-dortmund.de');
    student.flush('vorhanden', { status: 409, statusText: 'Conflict' });
    const ausleihe = http.expectOne((r) => r.url.endsWith('/ausleihen'));
    expect(ausleihe.request.body).toEqual(jasmine.objectContaining({ matrnr: 1234567, ekeyid: '12345' }));
    ausleihe.flush('Serverfehler', { status: 500, statusText: 'Error' });

    expect(texte().at(-1)).toBe('danger: Hinzufüge-Fehler bei Ausleihe 12345 Serverfehler');
    expect(navigieren).not.toHaveBeenCalled();
  });
});
