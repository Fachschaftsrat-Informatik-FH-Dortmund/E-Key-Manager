import { Component, inject } from '@angular/core';

import { AnmeldungService } from '../anmeldung/anmeldung.service';
import { NgOptimizedImage } from '@angular/common';

@Component({
    selector: 'app-navbar',
    templateUrl: './navbar.component.html',
    styleUrl: './navbar.component.css',
    imports: [NgOptimizedImage]
})
export class NavbarComponent {
  protected readonly anmeldung = inject(AnmeldungService);
}
