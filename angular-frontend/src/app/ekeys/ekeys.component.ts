import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { NgbModal } from '@ng-bootstrap/ng-bootstrap';

import { AnmeldungService } from '../anmeldung/anmeldung.service';
import { ApiService } from '../api/api.service';
import { fehlertext } from '../api/fehler';
import { Ekey } from '../api/typen';
import { MeldungenService } from '../meldungen/meldungen.service';
import { EkeyBearbeitenComponent } from './ekey-bearbeiten.component';
import { EkeysAnlegenComponent } from './ekeys-anlegen.component';
import { EkeysEntsperrenComponent } from './ekeys-entsperren.component';

@Component({
  selector: 'app-ekeys',
  imports: [RouterLink],
  templateUrl: './ekeys.component.html',
})
export class EkeysComponent {
  private readonly api = inject(ApiService);
  private readonly meldungen = inject(MeldungenService);
  private readonly modal = inject(NgbModal);
  protected readonly benutzer = inject(AnmeldungService).benutzer;

  private readonly ekeys = signal<Ekey[] | null>(null);
  protected readonly filter = signal('');

  protected readonly geladen = computed(() => this.ekeys() !== null);
  protected readonly sichtbar = computed(() => {
    const begriffe = this.filter().toLowerCase().split(/\s+/).filter(Boolean);
    return (this.ekeys() ?? []).filter((e) => {
      const text = [e.ekeyId, e.besitzer, e.zustand, e.berechtigung, e.notiz].join(' ').toLowerCase();
      return begriffe.every((begriff) => text.includes(begriff));
    });
  });

  constructor() {
    this.laden();
  }

  protected anlegen(): void {
    this.modal.open(EkeysAnlegenComponent).hidden.subscribe(() => this.laden());
  }

  protected entsperren(): void {
    this.modal.open(EkeysEntsperrenComponent).hidden.subscribe(() => this.laden());
  }

  protected bearbeiten(ekey: Ekey): void {
    const dialog = this.modal.open(EkeyBearbeitenComponent);
    (dialog.componentInstance as EkeyBearbeitenComponent).oeffnen(ekey);
    dialog.closed.subscribe(() => this.laden());
  }

  private laden(): void {
    this.api.ekeys().subscribe({
      next: (ekeys) => this.ekeys.set(ekeys),
      error: (fehler: unknown) => this.meldungen.fehler(fehlertext(fehler)),
    });
  }
}
