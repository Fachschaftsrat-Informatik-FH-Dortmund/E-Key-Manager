import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable, finalize, map } from 'rxjs';

import { AnmeldungService } from '../anmeldung/anmeldung.service';
import { ApiService } from '../api/api.service';
import { fehlertext } from '../api/fehler';
import { Ausleihe, Ekey } from '../api/typen';
import { BestaetigenService } from '../gemeinsam/bestaetigen.component';
import { MeldungenService } from '../meldungen/meldungen.service';

interface Treffer {
  offen: Ausleihe[];
  /** Nur bei der Suche nach einem E-Key. */
  ekey?: Ekey;
}

@Component({
  selector: 'app-rueckgabe',
  imports: [ReactiveFormsModule, DatePipe],
  templateUrl: './rueckgabe.component.html',
})
export class RueckgabeComponent {
  private readonly api = inject(ApiService);
  private readonly meldungen = inject(MeldungenService);
  private readonly bestaetigen = inject(BestaetigenService);
  protected readonly benutzer = inject(AnmeldungService).benutzer;

  protected readonly suche = new FormGroup({
    begriff: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.pattern(/\S/)] }),
  });
  protected readonly treffer = signal<Treffer | null>(null);
  protected readonly laeuft = signal(false);

  protected suchen(): void {
    this.ausfuehren(this.abfrage(this.suche.getRawValue().begriff.trim()), (treffer) => {
      const gesperrt = treffer.ekey?.zustand === 'gesperrt' && treffer.ekey.besitzer !== 'FSR';
      if (treffer.offen.length > 0 || gesperrt) {
        this.treffer.set(treffer);
      } else {
        this.meldungen.fehler('Dazu gibt es keine offene Ausleihe.');
      }
    });
  }

  protected zurueckgeben(ausleihe: Ausleihe): void {
    this.ausfuehren(this.api.rueckgabe(ausleihe.ausleihNr), () =>
      this.fertig(`E-Key ${ausleihe.ekeyId}: bitte ${ausleihe.pfand ?? 0} € Pfand auszahlen.`, 'Rückgabe gebucht'),
    );
  }

  protected async sperren(ekeyId: string): Promise<void> {
    const bestaetigt = await this.bestaetigen.fragen({
      titel: `E-Key ${ekeyId} sperren?`,
      text: 'Die Ausleihe endet und das Pfand wird einbehalten. Entsperren kann den E-Key nur ein Admin, das Pfand bleibt auch dann einbehalten.',
      aktion: 'E-Key sperren',
    });
    if (bestaetigt) {
      this.ausfuehren(this.api.sperren(ekeyId), () => this.fertig(`E-Key ${ekeyId}, kein Pfand auszahlen.`, 'E-Key gesperrt'));
    }
  }

  protected zuruecknehmen(ekeyId: string): void {
    this.ausfuehren(this.api.zuruecknehmen(ekeyId), () =>
      this.fertig(`E-Key ${ekeyId} bleibt gesperrt, kein Pfand auszahlen.`, 'E-Key zurückgenommen'),
    );
  }

  /** E-Key-IDs haben fünf Ziffern oder neun Zeichen, sieben Ziffern sind also immer eine Matrikelnummer. */
  private abfrage(begriff: string): Observable<Treffer> {
    if (/^\d{7}$/.test(begriff)) {
      return this.api.ausleihenSuchen({ matrikelnummer: Number(begriff) }).pipe(map((offen) => ({ offen })));
    }
    if (begriff.includes('@')) {
      return this.api.ausleihenSuchen({ emails: [begriff] }).pipe(map((offen) => ({ offen })));
    }
    return this.api.ekey(begriff).pipe(map(({ ekey, ausleihen }) => ({ ekey, offen: ausleihen.filter((a) => a.ende === null) })));
  }

  private ausfuehren<T>(aufruf: Observable<T>, danach: (ergebnis: T) => void): void {
    this.laeuft.set(true);
    aufruf.pipe(finalize(() => this.laeuft.set(false))).subscribe({
      next: danach,
      error: (fehler: unknown) => this.meldungen.fehler(fehlertext(fehler)),
    });
  }

  private fertig(text: string, titel: string): void {
    this.meldungen.erfolg(text, titel);
    this.treffer.set(null);
    this.suche.reset();
  }
}
