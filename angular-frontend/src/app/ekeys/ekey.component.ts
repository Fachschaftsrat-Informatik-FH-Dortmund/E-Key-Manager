import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { NgbModal } from '@ng-bootstrap/ng-bootstrap';
import { Observable, finalize } from 'rxjs';

import { AnmeldungService } from '../anmeldung/anmeldung.service';
import { ApiService } from '../api/api.service';
import { fehlertext } from '../api/fehler';
import { Ekey, EkeyMitVerlauf, VorgangArt } from '../api/typen';
import { BestaetigenService } from '../gemeinsam/bestaetigen.component';
import { DauerPipe } from '../gemeinsam/dauer.pipe';
import { MeldungenService } from '../meldungen/meldungen.service';
import { EkeyBearbeitenComponent } from './ekey-bearbeiten.component';
import { EkeysEntsperrenComponent } from './ekeys-entsperren.component';

/** Ein E-Key mit allen Ausleihen und dem Protokoll, wer was gebucht hat. */
@Component({
  selector: 'app-ekey',
  imports: [DatePipe, DauerPipe, RouterLink],
  templateUrl: './ekey.component.html',
})
export class EkeyComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly meldungen = inject(MeldungenService);
  private readonly bestaetigen = inject(BestaetigenService);
  private readonly modal = inject(NgbModal);
  private readonly router = inject(Router);
  protected readonly benutzer = inject(AnmeldungService).benutzer;

  /** Aus der Adresse. */
  readonly ekeyId = input.required<string>();
  protected readonly daten = signal<EkeyMitVerlauf | null>(null);
  protected readonly laeuft = signal(false);

  protected readonly vorgangText: Record<VorgangArt, string> = {
    ausleihe: 'Ausgeliehen',
    rueckgabe: 'Zurückgegeben',
    sperrung: 'Gesperrt',
    entsperrung: 'Entsperrt',
    gesperrt_zurueckgenommen: 'Gesperrt zurückgenommen',
    ekey_angelegt: 'E-Key angelegt',
    ekey_geaendert: 'E-Key bearbeitet',
    ekey_geloescht: 'E-Key gelöscht',
    student_geaendert: 'Angaben zur Person geändert',
  };

  ngOnInit(): void {
    this.laden();
  }

  protected bearbeiten(ekey: Ekey): void {
    const dialog = this.modal.open(EkeyBearbeitenComponent);
    (dialog.componentInstance as EkeyBearbeitenComponent).oeffnen(ekey);
    dialog.closed.subscribe(() => this.laden());
  }

  protected entsperren(ekey: Ekey): void {
    const dialog = this.modal.open(EkeysEntsperrenComponent);
    (dialog.componentInstance as EkeysEntsperrenComponent).vorbelegen(ekey.ekeyId, ekey.notiz ?? '');
    dialog.closed.subscribe(() => this.laden());
  }

  protected async sperren(ekey: Ekey): Promise<void> {
    const folge = ekey.besitzer === 'FSR' ? '' : 'Die Ausleihe endet und das Pfand wird einbehalten. ';
    if (await this.bestaetigen.fragen({
      titel: `E-Key ${ekey.ekeyId} sperren?`,
      text: `${folge}Entsperren kann den E-Key nur ein Admin.`,
      aktion: 'E-Key sperren',
    })) {
      this.ausfuehren(this.api.sperren(ekey.ekeyId), 'E-Key gesperrt', () => this.laden());
    }
  }

  protected zuruecknehmen(ekey: Ekey): void {
    this.ausfuehren(this.api.zuruecknehmen(ekey.ekeyId), 'E-Key zurückgenommen, kein Pfand auszahlen', () => this.laden());
  }

  protected async loeschen(ekey: Ekey): Promise<void> {
    if (await this.bestaetigen.fragen({
      titel: `E-Key ${ekey.ekeyId} löschen?`,
      text: 'Das lässt sich nicht rückgängig machen.',
      aktion: 'E-Key löschen',
    })) {
      this.ausfuehren(this.api.ekeyLoeschen(ekey.ekeyId), 'E-Key gelöscht', () => void this.router.navigateByUrl('/ekeys'));
    }
  }

  private laden(): void {
    this.api.ekey(this.ekeyId()).subscribe({
      next: (daten) => this.daten.set(daten),
      error: (fehler: unknown) => this.meldungen.fehler(fehlertext(fehler)),
    });
  }

  private ausfuehren(aufruf: Observable<unknown>, erfolg: string, danach: () => void): void {
    this.laeuft.set(true);
    aufruf.pipe(finalize(() => this.laeuft.set(false))).subscribe({
      next: () => {
        this.meldungen.erfolg(erfolg, this.ekeyId());
        danach();
      },
      error: (fehler: unknown) => this.meldungen.fehler(fehlertext(fehler)),
    });
  }
}
