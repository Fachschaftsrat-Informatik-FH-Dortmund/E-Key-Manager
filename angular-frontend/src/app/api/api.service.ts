import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { Ausleihe, Ekey, EkeyAenderung, EkeyMitVerlauf, Ich, NeueAusleihe, NeuerEkey, Suche, Vertragsdaten } from './typen';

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

  ekeyAnlegen(neu: NeuerEkey): Observable<Ekey> {
    return this.http.post<Ekey>('/api/ekeys', neu);
  }

  ekeyAendern(ekeyId: string, aenderung: EkeyAenderung): Observable<Ekey> {
    return this.http.put<Ekey>(ekeyPfad(ekeyId), aenderung);
  }

  ekeyLoeschen(ekeyId: string): Observable<void> {
    return this.http.delete<void>(ekeyPfad(ekeyId));
  }

  sperren(ekeyId: string): Observable<Ekey> {
    return this.http.post<Ekey>(`${ekeyPfad(ekeyId)}/sperren`, null);
  }

  zuruecknehmen(ekeyId: string): Observable<Ekey> {
    return this.http.post<Ekey>(`${ekeyPfad(ekeyId)}/zuruecknehmen`, null);
  }

  entsperren(ekeyId: string, notiz: string | null): Observable<Ekey> {
    return this.http.post<Ekey>(`${ekeyPfad(ekeyId)}/entsperren`, { notiz });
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
