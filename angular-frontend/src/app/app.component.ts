import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

import { MeldungenComponent } from './meldungen/meldungen.component';
import { NavbarComponent } from './navbar/navbar.component';

@Component({
  selector: 'app-root',
  imports: [NavbarComponent, RouterOutlet, MeldungenComponent],
  template: `
    <app-navbar />
    <main class="container">
      <router-outlet />
    </main>
    <app-meldungen />
  `,
})
export class AppComponent {}
