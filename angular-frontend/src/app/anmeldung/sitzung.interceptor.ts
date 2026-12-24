import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject, Injector } from '@angular/core';
import { catchError, throwError } from 'rxjs';

import { AnmeldungService } from './anmeldung.service';

/** Lehnt die API das Token ab, hilft nur eine neue Anmeldung. */
export const sitzungInterceptor: HttpInterceptorFn = (anfrage, weiter) => {
  // Erst im Fehlerfall holen: AnmeldungService braucht selbst HttpClient.
  const injector = inject(Injector);
  return weiter(anfrage).pipe(
    catchError((fehler: unknown) => {
      if (fehler instanceof HttpErrorResponse && fehler.status === 401 && anfrage.url.startsWith('/api/')) {
        injector.get(AnmeldungService).abgelaufen();
      }
      return throwError(() => fehler);
    }),
  );
};
