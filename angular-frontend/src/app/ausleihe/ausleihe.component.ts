import { Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';

import { ApiService } from '../api/api.service';
import { fehlercode, fehlertext } from '../api/fehler';
import { Ekey, Student } from '../api/typen';
import { drucken } from '../gemeinsam/drucken';
import { MeldungenService } from '../meldungen/meldungen.service';

const MAIL_ENDUNG = '@stud.fh-dortmund.de';
const text = (muster: RegExp) =>
  new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.pattern(muster)] });

/** Drei Schritte: Person, E-Key, Vertrag drucken und buchen. */
@Component({
  selector: 'app-ausleihe',
  imports: [ReactiveFormsModule],
  templateUrl: './ausleihe.component.html',
})
export class AusleiheComponent {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  private readonly meldungen = inject(MeldungenService);

  protected readonly person = new FormGroup({
    vorname: text(/\S/),
    nachname: text(/\S/),
    email: text(/^[a-zA-Z-]+\.[a-zA-Z-]+\d{3}$/),
    matrikelnummer: text(/^[1-9]\d{6}$/),
  });
  protected readonly auswahl = new FormGroup({ ekeyId: text(/\S/) });
  protected readonly notiz = new FormControl('', { nonNullable: true });
  protected readonly studienbescheinigung = new FormControl(true, { nonNullable: true });

  protected readonly schritt = signal<'person' | 'ekey' | 'abschluss'>('person');
  protected readonly student = signal<Student | null>(null);
  protected readonly ekey = signal<Ekey | null>(null);
  /** Aus früheren Ausleihen, zum Vergleich bei abweichenden Daten. */
  protected readonly gespeichert = signal<Student | null>(null);
  protected readonly weichtAb = signal(false);
  protected readonly laeuft = signal(false);

  protected personPruefen(): void {
    const eingabe = this.person.getRawValue();
    const student: Student = {
      matrikelnummer: Number(eingabe.matrikelnummer),
      vorname: eingabe.vorname.trim(),
      nachname: eingabe.nachname.trim(),
      email: eingabe.email + MAIL_ENDUNG,
    };
    this.laeuft.set(true);
    this.api
      .ausleihenSuchen({ matrikelnummer: student.matrikelnummer, alle: true })
      .pipe(finalize(() => this.laeuft.set(false)))
      .subscribe({
        next: (ausleihen) => {
          const offen = ausleihen.find((a) => a.ende === null);
          if (offen) {
            this.meldungen.fehler(
              `Zu dieser Matrikelnummer ist bereits der E-Key ${offen.ekeyId ?? 'ohne ID'} ausgeliehen.`,
              'Ausleihe existiert bereits',
            );
            return;
          }
          this.gespeichert.set(ausleihen.find((a) => a.student)?.student ?? null);
          this.student.set(student);
          this.weichtAb.set(false);
          this.schritt.set('ekey');
        },
        error: (fehler: unknown) => this.meldungen.fehler(fehlertext(fehler)),
      });
  }

  protected ekeyPruefen(): void {
    this.laeuft.set(true);
    this.api
      .ekey(this.auswahl.getRawValue().ekeyId.trim())
      .pipe(finalize(() => this.laeuft.set(false)))
      .subscribe({
        next: ({ ekey }) => {
          if (ekey.zustand !== 'funktioniert') {
            this.meldungen.fehler(`Der E-Key ist ${ekey.zustand}.`, 'E-Key nicht ausleihbar');
            return;
          }
          if (ekey.besitzer !== 'FSR') {
            const grund = ekey.besitzer === 'Student' ? 'Der E-Key ist bereits ausgeliehen.' : 'Der E-Key ist als verloren gemeldet.';
            this.meldungen.fehler(grund, 'E-Key nicht ausleihbar');
            return;
          }
          this.ekey.set(ekey);
          this.schritt.set('abschluss');
          this.vertragDrucken();
        },
        error: (fehler: unknown) => this.meldungen.fehler(fehlertext(fehler)),
      });
  }

  protected vertragDrucken(): void {
    this.api.vertrag({ ekeyId: this.ekey()!.ekeyId, student: this.student()! }).subscribe({
      next: drucken,
      error: (fehler: unknown) => this.meldungen.fehler(fehlertext(fehler), 'Der Vertrag lässt sich nicht drucken'),
    });
  }

  protected ausleihen(stammdatenErsetzen = false): void {
    const ekeyId = this.ekey()!.ekeyId;
    this.laeuft.set(true);
    this.api
      .ausleihe({
        ekeyId,
        student: this.student()!,
        hatStudienbescheinigung: this.studienbescheinigung.value,
        notiz: this.notiz.value.trim() || null,
        stammdatenErsetzen,
      })
      .pipe(finalize(() => this.laeuft.set(false)))
      .subscribe({
        next: ({ pfand }) => {
          this.meldungen.erfolg(`E-Key ${ekeyId}, ${pfand} € Pfand`, 'Ausleihe gebucht');
          void this.router.navigateByUrl('/');
        },
        error: (fehler: unknown) => {
          if (fehlercode(fehler) === 'student_weicht_ab') {
            this.weichtAb.set(true);
          } else {
            this.meldungen.fehler(fehlertext(fehler), 'Ausleihe nicht gebucht');
          }
        },
      });
  }
}
