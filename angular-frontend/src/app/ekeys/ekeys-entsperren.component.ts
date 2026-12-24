import { Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { NgbActiveModal } from '@ng-bootstrap/ng-bootstrap';

import { ApiService } from '../api/api.service';
import { MeldungenService } from '../meldungen/meldungen.service';
import { EkeyIdsFeldComponent } from './ekey-ids-feld.component';
import { ekeyIds } from './ekey-ids';
import { Sammelergebnis, nacheinander } from './nacheinander';

@Component({
  imports: [ReactiveFormsModule, EkeyIdsFeldComponent],
  template: `
    <form [formGroup]="formular" (ngSubmit)="entsperren()">
      <div class="modal-header">
        <h2 class="modal-title fs-5">E-Keys entsperren</h2>
        <button type="button" class="btn-close" aria-label="Schließen" (click)="dialog.dismiss()"></button>
      </div>
      <div class="modal-body">
        <p>Erst eintragen, wenn die E-Keys tatsächlich wieder freigeschaltet sind.</p>
        <app-ekey-ids-feld [feld]="formular.controls.ids" [fehler]="fehler()" />
        <label class="form-label" for="notiz">Notiz</label>
        <textarea id="notiz" class="form-control" rows="2" formControlName="notiz" aria-describedby="notiz-hilfe"></textarea>
        <div class="form-text" id="notiz-hilfe">Ersetzt die bisherige Notiz. Ohne Eingabe wird sie gelöscht.</div>
      </div>
      <div class="modal-footer">
        <button type="submit" class="btn btn-primary" [disabled]="formular.invalid || laeuft()">Entsperren</button>
      </div>
    </form>
  `,
})
export class EkeysEntsperrenComponent {
  private readonly api = inject(ApiService);
  private readonly meldungen = inject(MeldungenService);
  protected readonly dialog = inject(NgbActiveModal);

  protected readonly laeuft = signal(false);
  protected readonly fehler = signal<Sammelergebnis['fehler']>([]);
  protected readonly formular = new FormGroup({
    // Ohne Formatprüfung, damit auch E-Keys aus dem Altbestand gehen. Unbekannte meldet das Backend.
    ids: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.pattern(/[^\s,]/)] }),
    notiz: new FormControl('', { nonNullable: true }),
  });

  vorbelegen(ekeyId: string, notiz: string): void {
    this.formular.setValue({ ids: ekeyId, notiz });
  }

  protected entsperren(): void {
    const { ids, notiz } = this.formular.getRawValue();
    this.laeuft.set(true);
    nacheinander(ekeyIds(ids), (ekeyId) => this.api.entsperren(ekeyId, notiz.trim() || null)).subscribe(({ erledigt, fehler }) => {
      this.laeuft.set(false);
      if (erledigt.length > 0) {
        this.meldungen.erfolg(erledigt.join(', '), 'E-Keys entsperrt');
      }
      this.fehler.set(fehler);
      if (fehler.length === 0) {
        this.dialog.close();
      } else {
        this.formular.controls.ids.setValue(fehler.map((f) => f.ekeyId).join('\n'));
      }
    });
  }
}
