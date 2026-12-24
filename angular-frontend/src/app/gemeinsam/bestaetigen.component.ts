import { Component, Injectable, inject, signal } from '@angular/core';
import { NgbActiveModal, NgbModal } from '@ng-bootstrap/ng-bootstrap';

export interface Frage {
  titel: string;
  text: string;
  /** Beschriftung des Knopfs, der die Aktion auslöst. */
  aktion: string;
}

@Component({
  template: `
    <div class="modal-header">
      <h2 class="modal-title fs-5" id="frage-titel">{{ frage()?.titel }}</h2>
      <button type="button" class="btn-close" aria-label="Abbrechen" (click)="dialog.dismiss()"></button>
    </div>
    <div class="modal-body">{{ frage()?.text }}</div>
    <div class="modal-footer">
      <button type="button" class="btn btn-secondary" ngbAutofocus (click)="dialog.dismiss()">Abbrechen</button>
      <button type="button" class="btn btn-danger" (click)="dialog.close(true)">{{ frage()?.aktion }}</button>
    </div>
  `,
})
class BestaetigenComponent {
  protected readonly dialog = inject(NgbActiveModal);
  readonly frage = signal<Frage | null>(null);
}

@Injectable({ providedIn: 'root' })
export class BestaetigenService {
  private readonly modal = inject(NgbModal);

  /** Fragt nach und liefert `false`, wenn der Dialog anders als über die Aktion endet. */
  async fragen(frage: Frage): Promise<boolean> {
    const dialog = this.modal.open(BestaetigenComponent, { ariaLabelledBy: 'frage-titel' });
    (dialog.componentInstance as BestaetigenComponent).frage.set(frage);
    return dialog.result.then(
      () => true,
      () => false,
    );
  }
}
