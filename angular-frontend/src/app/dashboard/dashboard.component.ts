import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';

import { ApiService } from '../api/api.service';
import { fehlertext } from '../api/fehler';
import { Besitzer, Ekey, Zustand } from '../api/typen';
import { herunterladen } from '../gemeinsam/herunterladen';
import { MeldungenService } from '../meldungen/meldungen.service';

@Component({
  selector: 'app-dashboard',
  imports: [RouterLink],
  templateUrl: './dashboard.component.html',
})
export class DashboardComponent {
  private readonly ekeys = signal<Ekey[] | null>(null);

  protected readonly imTresor = this.anzahl('funktioniert', 'FSR');
  protected readonly ausgegeben = this.anzahl('funktioniert', 'Student');
  protected readonly funktionierend = this.anzahl('funktioniert');
  protected readonly zuEntsperren = computed(() => this.ekeys()?.filter((e) => e.zustand === 'gesperrt' && e.besitzer === 'FSR') ?? []);

  constructor() {
    const meldungen = inject(MeldungenService);
    inject(ApiService)
      .ekeys()
      .subscribe({
        next: (ekeys) => this.ekeys.set(ekeys),
        error: (fehler: unknown) => meldungen.fehler(fehlertext(fehler)),
      });
  }

  protected listeSpeichern(): void {
    herunterladen('zuentsperren.csv', this.zuEntsperren().map((e) => `${e.ekeyId}\n`).join(''));
  }

  /** Vor dem Laden ein Strich statt einer falschen Null. */
  private anzahl(zustand: Zustand, besitzer?: Besitzer) {
    return computed(
      () => this.ekeys()?.filter((e) => e.zustand === zustand && (!besitzer || e.besitzer === besitzer)).length ?? '–',
    );
  }
}
