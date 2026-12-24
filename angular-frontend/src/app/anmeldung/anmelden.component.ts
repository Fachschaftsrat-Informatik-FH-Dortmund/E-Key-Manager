import { Component, inject, ChangeDetectionStrategy } from '@angular/core';

import { AnmeldungService } from './anmeldung.service';

@Component({
  selector: 'app-anmelden',
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <div class="row justify-content-center text-center">
      <div class="col col-sm-10 col-lg-5">
        <img src="assets/images/fsrlogo_white.svg" class="img-fluid" alt="Fachschaftsrat Informatik" />
        <h1 class="mt-2 mb-3">E-Key-Manager</h1>
        @if (anmeldung.hinweis(); as hinweis) {
          <div class="alert alert-warning" role="alert">{{ hinweis }}</div>
        }
        @if (anmeldung.ohneZugriff()) {
          <!-- Erst abmelden, sonst nimmt Authentik wieder dasselbe Konto. -->
          <button type="button" class="btn btn-primary" (click)="anmeldung.abmelden()">Mit anderem Konto anmelden</button>
        } @else {
          <button type="button" class="btn btn-primary" (click)="anmeldung.anmelden()">Mit FSR-Konto anmelden</button>
        }
      </div>
    </div>
  `,
})
export class AnmeldenComponent {
  protected readonly anmeldung = inject(AnmeldungService);
}
