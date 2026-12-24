import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';

import { AnmeldungService } from './anmeldung.service';

export const nurAngemeldet: CanActivateFn = (_route, ziel) => {
  const anmeldung = inject(AnmeldungService);
  if (anmeldung.benutzer()) {
    return true;
  }
  anmeldung.merkeZiel(ziel.url);
  return inject(Router).parseUrl('/anmelden');
};

export const nurAbgemeldet: CanActivateFn = () =>
  inject(AnmeldungService).benutzer() ? inject(Router).parseUrl('/') : true;

export const nurAdmin: CanActivateFn = () => (inject(AnmeldungService).benutzer()?.admin ? true : inject(Router).parseUrl('/'));
