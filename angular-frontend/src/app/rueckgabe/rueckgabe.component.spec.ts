import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ReactiveFormsModule } from '@angular/forms';

import { MeldungenService } from '../meldungen/meldungen.service';
import { RueckgabeComponent } from './rueckgabe.component';

describe('RueckgabeComponent', () => {
  let fixture: ComponentFixture<RueckgabeComponent>;
  let seite: HTMLElement;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      declarations: [RueckgabeComponent],
      imports: [ReactiveFormsModule],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    fixture = TestBed.createComponent(RueckgabeComponent);
    seite = fixture.nativeElement;
    http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  function suchen(ekeyId: string, ausleihen: object[]): void {
    seite.querySelector<HTMLInputElement>('#option1')!.click();
    fixture.detectChanges();
    const feld = seite.querySelector<HTMLInputElement>('[formControlName=id]')!;
    feld.value = ekeyId;
    feld.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    seite.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    http.expectOne((r) => r.url.endsWith(`/ausleihen?ekeyid=${ekeyId}`)).flush(ausleihen);
    fixture.detectChanges();
  }

  const klicken = (text: string) =>
    Array.from(seite.querySelectorAll('button')).find((b) => b.textContent!.includes(text))!.click();

  it('zeigt die gefundene Ausleihe und meldet einen Fehler beim Abschließen', () => {
    suchen('12345', [{ ausleihnr: 7, ekeyid: '12345', matrnr: 1234567 }]);
    expect(seite.textContent).toContain('1234567');

    klicken('Rückgabe abschließen');

    const anfrage = http.expectOne((r) => r.url.endsWith('/ausleihen/end'));
    expect(anfrage.request.body).toEqual({ ekeyid: '12345' });
    anfrage.flush('Serverfehler', { status: 500, statusText: 'Error' });
    expect(TestBed.inject(MeldungenService).aktuelle()[0]).toEqual(
      jasmine.objectContaining({ art: 'danger', text: 'Serverfehler' }),
    );
  });

  it('warnt bei einem gesperrten E-Key vor der Auszahlung', () => {
    suchen('12345', []);
    http.expectOne((r) => r.url.endsWith('/ekeys/12345')).flush([{ ekeyid: '12345', zustand: 'gesperrt', besitzer: 'verloren' }]);
    fixture.detectChanges();

    expect(seite.textContent).toContain('keinen Pfand auszahlen');
  });
});
