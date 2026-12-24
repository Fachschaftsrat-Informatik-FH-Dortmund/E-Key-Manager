import { Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { NgbActiveModal } from '@ng-bootstrap/ng-bootstrap';

import { ApiService } from '../api/api.service';
import { Berechtigung, Zustand } from '../api/typen';
import { MeldungenService } from '../meldungen/meldungen.service';
import { EkeyIdsFeldComponent } from './ekey-ids-feld.component';
import { ekeyIds, ekeyIdsGueltig } from './ekey-ids';
import { Sammelergebnis, nacheinander } from './nacheinander';

@Component({
  imports: [ReactiveFormsModule, EkeyIdsFeldComponent],
  template: `
    <form [formGroup]="formular" (ngSubmit)="anlegen()">
      <div class="modal-header">
        <h2 class="modal-title fs-5">E-Keys anlegen</h2>
        <button type="button" class="btn-close" aria-label="Schließen" (click)="dialog.dismiss()"></button>
      </div>
      <div class="modal-body">
        <app-ekey-ids-feld [feld]="formular.controls.ids" [fehler]="fehler()" />
        <label class="form-label" for="berechtigung">Berechtigung</label>
        <select id="berechtigung" class="form-select mb-3" formControlName="berechtigung">
          <option>STUD</option>
          <option>FSRF</option>
          <option>FSR</option>
        </select>
        <label class="form-label" for="zustand">Zustand</label>
        <select id="zustand" class="form-select mb-3" formControlName="zustand">
          <option>funktioniert</option>
          <option>defekt</option>
          <option>gesperrt</option>
        </select>
        <label class="form-label" for="notiz">Notiz</label>
        <textarea id="notiz" class="form-control" rows="2" formControlName="notiz"></textarea>
      </div>
      <div class="modal-footer">
        <button type="submit" class="btn btn-primary" [disabled]="formular.invalid || laeuft()">Anlegen</button>
      </div>
    </form>
  `,
})
export class EkeysAnlegenComponent {
  private readonly api = inject(ApiService);
  private readonly meldungen = inject(MeldungenService);
  protected readonly dialog = inject(NgbActiveModal);

  protected readonly laeuft = signal(false);
  protected readonly fehler = signal<Sammelergebnis['fehler']>([]);
  protected readonly formular = new FormGroup({
    ids: new FormControl('', { nonNullable: true, validators: ekeyIdsGueltig }),
    berechtigung: new FormControl<Berechtigung>('STUD', { nonNullable: true }),
    zustand: new FormControl<Zustand>('funktioniert', { nonNullable: true }),
    notiz: new FormControl('', { nonNullable: true }),
  });

  protected anlegen(): void {
    const { ids, berechtigung, zustand, notiz } = this.formular.getRawValue();
    this.laeuft.set(true);
    nacheinander(ekeyIds(ids), (ekeyId) =>
      this.api.ekeyAnlegen({ ekeyId, berechtigung, zustand, notiz: notiz.trim() || null }),
    ).subscribe(({ erledigt, fehler }) => {
      this.laeuft.set(false);
      if (erledigt.length > 0) {
        this.meldungen.erfolg(erledigt.join(', '), 'E-Keys angelegt');
      }
      this.fehler.set(fehler);
      if (fehler.length === 0) {
        this.dialog.close();
      } else {
        // Nur die offenen IDs bleiben zum Korrigieren stehen.
        this.formular.controls.ids.setValue(fehler.map((f) => f.ekeyId).join('\n'));
      }
    });
  }
}
