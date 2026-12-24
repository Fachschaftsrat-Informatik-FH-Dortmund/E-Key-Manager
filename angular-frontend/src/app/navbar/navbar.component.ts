import { Component, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { NgbCollapse, NgbDropdownModule } from '@ng-bootstrap/ng-bootstrap';

import { AnmeldungService } from '../anmeldung/anmeldung.service';

@Component({
  selector: 'app-navbar',
  imports: [RouterLink, RouterLinkActive, NgbCollapse, NgbDropdownModule],
  templateUrl: './navbar.component.html',
})
export class NavbarComponent {
  protected readonly anmeldung = inject(AnmeldungService);
  protected readonly offen = signal(false);

  protected readonly seiten = [
    { pfad: '/', titel: 'Dashboard' },
    { pfad: '/ausleihe', titel: 'Ausleihe' },
    { pfad: '/rueckgabe', titel: 'Rückgabe' },
    { pfad: '/ausleihen', titel: 'Übersicht' },
    { pfad: '/ekeys', titel: 'E-Keys' },
  ];
}
