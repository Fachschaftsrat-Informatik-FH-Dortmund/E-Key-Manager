import { Injectable, signal } from '@angular/core';

export interface Meldung {
  art: 'success' | 'info' | 'warning' | 'danger';
  text: string;
  titel?: string;
}

/** Kurze Rückmeldungen am Bildschirmrand, angezeigt von MeldungenComponent. */
@Injectable({ providedIn: 'root' })
export class MeldungenService {
  readonly aktuelle = signal<readonly Meldung[]>([]);

  erfolg(text: string, titel?: string): void {
    this.zeigen({ art: 'success', text, titel });
  }

  info(text: string, titel?: string): void {
    this.zeigen({ art: 'info', text, titel });
  }

  warnung(text: string, titel?: string): void {
    this.zeigen({ art: 'warning', text, titel });
  }

  fehler(text: string, titel?: string): void {
    this.zeigen({ art: 'danger', text, titel });
  }

  schliessen(meldung: Meldung): void {
    this.aktuelle.update((alle) => alle.filter((m) => m !== meldung));
  }

  private zeigen(meldung: Meldung): void {
    this.aktuelle.update((alle) => [...alle, meldung]);
  }
}
