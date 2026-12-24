import { Component, inject, ChangeDetectionStrategy } from '@angular/core';
import { NgbToast } from '@ng-bootstrap/ng-bootstrap';

import { MeldungenService } from './meldungen.service';

@Component({
  selector: 'app-meldungen',
  imports: [NgbToast],
  template: `
    @for (meldung of meldungen.aktuelle(); track meldung) {
      <ngb-toast
        [class]="'text-bg-' + meldung.art"
        [delay]="meldung.art === 'danger' ? 10000 : 5000"
        (hidden)="meldungen.schliessen(meldung)"
      >
        <div class="d-flex">
          <div class="flex-grow-1 text-break">
            @if (meldung.titel) {
              <strong class="d-block">{{ meldung.titel }}</strong>
            }
            {{ meldung.text }}
          </div>
          <button type="button" class="btn-close ms-2" aria-label="Schließen" (click)="meldungen.schliessen(meldung)"></button>
        </div>
      </ngb-toast>
    }
  `,
  changeDetection: ChangeDetectionStrategy.Eager,
  host: { class: 'toast-container position-fixed bottom-0 end-0 p-3', 'aria-live': 'polite' },
})
export class MeldungenComponent {
  protected readonly meldungen = inject(MeldungenService);
}
