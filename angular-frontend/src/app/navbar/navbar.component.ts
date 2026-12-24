import { Component, inject, ChangeDetectionStrategy } from '@angular/core';

import { AnmeldungService } from '../anmeldung/anmeldung.service';

@Component({
    selector: 'app-navbar',
    templateUrl: './navbar.component.html',
    styleUrl: './navbar.component.css',
    changeDetection: ChangeDetectionStrategy.Eager,
    standalone: false
})
export class NavbarComponent {
  protected readonly anmeldung = inject(AnmeldungService);
}
