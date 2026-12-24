import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { Ausleihe, Ekey, EkeyMitVerlauf, Ich, NeueAusleihe, Suche, Vertragsdaten } from './typen';

/** Alle Aufrufe der API. Matrikelnummern und Mailadressen stehen nie in der URL. */
@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);

  ich(): Observable<Ich> {
    return this.http.get<Ich>('/api/ich');
  }

  ekeys(): Observable<Ekey[]> {
    return this.http.get<Ekey[]>('/api/ekeys');
  }

  ekey(ekeyId: string): Observable<EkeyMitVerlauf> {
    return this.http.get<EkeyMitVerlauf>(ekeyPfad(ekeyId));
  }

  sperren(ekeyId: string): Observable<Ekey> {
    return this.http.post<Ekey>(`${ekeyPfad(ekeyId)}/sperren`, null);
  }

  zuruecknehmen(ekeyId: string): Observable<Ekey> {
    return this.http.post<Ekey>(`${ekeyPfad(ekeyId)}/zuruecknehmen`, null);
  }

  ausleihen(alle = false): Observable<Ausleihe[]> {
    return this.http.get<Ausleihe[]>('/api/ausleihen', { params: { alle } });
  }

  ausleihenSuchen(suche: Suche): Observable<Ausleihe[]> {
    return this.http.post<Ausleihe[]>('/api/ausleihen/suche', suche);
  }

  ausleihe(neu: NeueAusleihe): Observable<Ausleihe> {
    return this.http.post<Ausleihe>('/api/ausleihen', neu);
  }

  rueckgabe(ausleihNr: number): Observable<Ausleihe> {
    return this.http.post<Ausleihe>(`/api/ausleihen/${ausleihNr}/rueckgabe`, null);
  }

  /** Leihvertrag als HTML-Seite mit zwei Exemplaren. */
  vertrag(daten: Vertragsdaten): Observable<string> {
    return this.http.post('/api/vertrag', daten, { responseType: 'text' });
  }
}

const ekeyPfad = (ekeyId: string) => `/api/ekeys/${encodeURIComponent(ekeyId)}`;
