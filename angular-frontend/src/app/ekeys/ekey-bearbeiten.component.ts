import { Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { NgbActiveModal } from '@ng-bootstrap/ng-bootstrap';
import { finalize } from 'rxjs';

import { ApiService } from '../api/api.service';
import { fehlertext } from '../api/fehler';
import { Berechtigung, Ekey } from '../api/typen';
import { MeldungenService } from '../meldungen/meldungen.service';

/** Besitzer und Zustand ändern sich nur über Ausleihe, Rückgabe und Sperren. */
@Component({
  imports: [ReactiveFormsModule],
  template: `
    <form [formGroup]="formular" (ngSubmit)="speichern()">
      <div class="modal-header">
        <h2 class="modal-title fs-5">E-Key {{ ekeyId() }} bearbeiten</h2>
        <button type="button" class="btn-close" aria-label="Abbrechen" (click)="dialog.dismiss()"></button>
      </div>
      <div class="modal-body">
        <label class="form-label" for="berechtigung">Berechtigung</label>
        <select id="berechtigung" class="form-select mb-3" formControlName="berechtigung">
          <option>STUD</option>
          <option>FSRF</option>
          <option>FSR</option>
        </select>
        <label class="form-label" for="notiz">Notiz</label>
        <textarea id="notiz" class="form-control" rows="3" formControlName="notiz"></textarea>
      </div>
      <div class="modal-footer">
        <button type="submit" class="btn btn-primary" [disabled]="laeuft()">Speichern</button>
      </div>
    </form>
  `,
})
export class EkeyBearbeitenComponent {
  private readonly api = inject(ApiService);
  private readonly meldungen = inject(MeldungenService);
  protected readonly dialog = inject(NgbActiveModal);

  protected readonly ekeyId = signal('');
  protected readonly laeuft = signal(false);
  protected readonly formular = new FormGroup({
    berechtigung: new FormControl<Berechtigung>('STUD', { nonNullable: true }),
    notiz: new FormControl('', { nonNullable: true }),
  });

  oeffnen(ekey: Ekey): void {
    this.ekeyId.set(ekey.ekeyId);
    this.formular.setValue({ berechtigung: ekey.berechtigung, notiz: ekey.notiz ?? '' });
  }

  protected speichern(): void {
    const { berechtigung, notiz } = this.formular.getRawValue();
    this.laeuft.set(true);
    this.api
      .ekeyAendern(this.ekeyId(), { berechtigung, notiz: notiz.trim() || null })
      .pipe(finalize(() => this.laeuft.set(false)))
      .subscribe({
        next: () => {
          this.meldungen.erfolg(`E-Key ${this.ekeyId()} gespeichert`);
          this.dialog.close();
        },
        error: (fehler: unknown) => this.meldungen.fehler(fehlertext(fehler), 'Nicht gespeichert'),
      });
  }
}
