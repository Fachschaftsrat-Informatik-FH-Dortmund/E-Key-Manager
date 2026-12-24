import { Component, inject } from '@angular/core';

import { ApiService } from '../api/api.service';
import { fehlertext } from '../api/fehler';
import { herunterladen } from '../gemeinsam/herunterladen';
import { MeldungenService } from '../meldungen/meldungen.service';

@Component({
  selector: 'app-rueckmeldung',
  template: `
    <h1 class="mt-3 mb-3">Rückmeldung</h1>
    <p>Mailadressen aller Personen, die gerade einen E-Key haben, mit Komma getrennt. Beim Versand bitte ins BCC-Feld.</p>
    <button type="button" class="btn btn-primary" (click)="speichern()">Mailliste speichern</button>
  `,
})
export class RueckmeldungComponent {
  private readonly api = inject(ApiService);
  private readonly meldungen = inject(MeldungenService);

  protected speichern(): void {
    this.api.ausleihen().subscribe({
      next: (ausleihen) => {
        const adressen = new Set(ausleihen.flatMap((a) => a.student?.email ?? []));
        herunterladen('mailinglisteRueckmeldung.txt', [...adressen].join(','));
      },
      error: (fehler: unknown) => this.meldungen.fehler(fehlertext(fehler)),
    });
  }
}
