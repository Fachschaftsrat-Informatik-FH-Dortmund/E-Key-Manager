import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';

import { ApiService } from '../api/api.service';
import { fehlertext } from '../api/fehler';
import { Ausleihe, Berechtigung } from '../api/typen';
import { DauerPipe } from '../gemeinsam/dauer.pipe';
import { drucken } from '../gemeinsam/drucken';
import { MeldungenService } from '../meldungen/meldungen.service';

/** Offene Ausleihen, auf Wunsch auch beendete. Der Filter arbeitet nur im Browser. */
@Component({
  selector: 'app-ausleihen',
  imports: [DatePipe, DauerPipe, RouterLink],
  templateUrl: './ausleihen.component.html',
})
export class AusleihenComponent {
  private readonly api = inject(ApiService);
  private readonly meldungen = inject(MeldungenService);

  private readonly ausleihen = signal<Ausleihe[] | null>(null);
  protected readonly berechtigungen = signal(new Map<string, Berechtigung>());
  protected readonly mitBeendeten = signal(false);
  protected readonly filter = signal('');

  protected readonly geladen = computed(() => this.ausleihen() !== null);
  protected readonly sichtbar = computed(() => {
    const begriffe = this.filter().toLowerCase().split(/\s+/).filter(Boolean);
    return (this.ausleihen() ?? []).filter((a) => {
      const text = [a.ekeyId, a.student?.vorname, a.student?.nachname, a.student?.matrikelnummer, a.student?.email].join(' ').toLowerCase();
      return begriffe.every((begriff) => text.includes(begriff));
    });
  });

  constructor() {
    this.laden();
  }

  protected beendeteZeigen(zeigen: boolean): void {
    this.mitBeendeten.set(zeigen);
    this.laden();
  }

  /** Alle Ausleihen derselben Person, auch beendete. */
  protected verlaufZeigen(matrikelnummer: number): void {
    this.filter.set(String(matrikelnummer));
    this.beendeteZeigen(true);
  }

  protected vertragDrucken({ ekeyId, student }: Ausleihe): void {
    this.api.vertrag({ ekeyId: ekeyId!, student: student! }).subscribe({
      next: drucken,
      error: (fehler: unknown) => this.meldungen.fehler(fehlertext(fehler), 'Der Vertrag lässt sich nicht drucken'),
    });
  }

  private laden(): void {
    const alle = this.mitBeendeten();
    forkJoin([this.api.ausleihen(alle), this.api.ekeys()]).subscribe({
      next: ([ausleihen, ekeys]) => {
        // Eine langsame Antwort darf eine spätere Auswahl nicht überschreiben.
        if (alle === this.mitBeendeten()) {
          this.berechtigungen.set(new Map(ekeys.map((e) => [e.ekeyId, e.berechtigung])));
          this.ausleihen.set(ausleihen);
        }
      },
      error: (fehler: unknown) => this.meldungen.fehler(fehlertext(fehler)),
    });
  }
}
