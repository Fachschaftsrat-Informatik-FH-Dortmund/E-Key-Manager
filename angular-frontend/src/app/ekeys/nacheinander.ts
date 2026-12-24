import { Observable, catchError, concatMap, from, map, of, toArray } from 'rxjs';

import { fehlertext } from '../api/fehler';

export interface Sammelergebnis {
  erledigt: string[];
  fehler: { ekeyId: string; text: string }[];
}

/** Führt eine Aktion je E-Key aus. Ein Fehler bei einem E-Key hält die übrigen nicht auf. */
export function nacheinander(ids: string[], aktion: (ekeyId: string) => Observable<unknown>): Observable<Sammelergebnis> {
  return from(ids).pipe(
    concatMap((ekeyId) =>
      aktion(ekeyId).pipe(
        map(() => ({ ekeyId, text: '' })),
        catchError((fehler: unknown) => of({ ekeyId, text: fehlertext(fehler) })),
      ),
    ),
    toArray(),
    map((alle) => ({ erledigt: alle.filter((e) => !e.text).map((e) => e.ekeyId), fehler: alle.filter((e) => e.text) })),
  );
}
