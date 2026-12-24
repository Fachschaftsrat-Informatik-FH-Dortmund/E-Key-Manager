import { Component, input } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';

import { Sammelergebnis } from './nacheinander';

/** Eingabe mehrerer E-Key-IDs, dazu die Fehler der letzten Sammelaktion. */
@Component({
  selector: 'app-ekey-ids-feld',
  imports: [ReactiveFormsModule],
  template: `
    @if (fehler().length > 0) {
      <div class="alert alert-danger" role="alert">
        @for (eintrag of fehler(); track eintrag.ekeyId) {
          <div><strong>{{ eintrag.ekeyId }}</strong>: {{ eintrag.text }}</div>
        }
      </div>
    }
    <label class="form-label" for="ids">E-Key-IDs</label>
    <textarea id="ids" class="form-control" rows="3" [formControl]="feld()" aria-describedby="ids-hilfe"
      [class.is-invalid]="feld().dirty && feld().hasError('ekeyIds')"></textarea>
    <div class="form-text mb-3" id="ids-hilfe">
      @if (feld().dirty && feld().hasError('ekeyIds')) {
        <span class="text-danger">Ungültig: {{ feld().getError('ekeyIds').join(', ') }}.</span>
      }
      Neun Zeichen oder fünf Ziffern. Mehrere mit Komma, Leerzeichen oder Zeilenumbruch trennen.
    </div>
  `,
})
export class EkeyIdsFeldComponent {
  readonly feld = input.required<FormControl<string>>();
  readonly fehler = input.required<Sammelergebnis['fehler']>();
}
