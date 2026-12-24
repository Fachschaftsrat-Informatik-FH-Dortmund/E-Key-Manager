import { Location } from '@angular/common';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { LoginResponse, OidcSecurityService } from 'angular-auth-oidc-client';
import { Observable, catchError, of, switchMap, tap, timeout } from 'rxjs';

export interface Benutzer {
  name: string | null;
  admin: boolean;
}

const ZIEL = 'ziel-nach-anmeldung';

/** Anmeldung über Authentik. Rechte prüft das Backend, `admin` blendet Aktionen nur aus. */
@Injectable({ providedIn: 'root' })
export class AnmeldungService {
  private readonly oidc = inject(OidcSecurityService);
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly location = inject(Location);

  readonly benutzer = signal<Benutzer | null>(null);
  readonly hinweis = signal<string | null>(null);
  /** Angemeldet, aber in keiner der beiden Gruppen. */
  readonly ohneZugriff = signal(false);

  /** Läuft vor der ersten Navigation und scheitert nie, damit immer eine Seite erscheint. */
  starten(): Observable<Benutzer | null> {
    this.oidc.isAuthenticated$.subscribe(({ isAuthenticated }) => {
      if (!isAuthenticated && this.benutzer()) {
        this.abgelaufen();
      }
    });

    return this.oidc.checkAuth().pipe(
      switchMap((ergebnis) => (ergebnis.isAuthenticated ? of(ergebnis) : this.erneuern(ergebnis))),
      switchMap(({ isAuthenticated, errorMessage }) => {
        if (isAuthenticated) {
          return this.http.get<Benutzer>('/api/ich');
        }
        if (errorMessage) {
          this.hinweis.set('Die Anmeldung hat nicht geklappt. Bitte noch einmal versuchen.');
        }
        return of(null);
      }),
      tap((benutzer) => {
        this.benutzer.set(benutzer);
        const ziel = sessionStorage.getItem(ZIEL);
        if (benutzer && ziel) {
          sessionStorage.removeItem(ZIEL);
          this.location.replaceState(ziel);
        }
      }),
      catchError((fehler: unknown) => {
        this.ohneZugriff.set(fehler instanceof HttpErrorResponse && fehler.status === 403);
        this.hinweis.set(
          this.ohneZugriff()
            ? 'Dein Konto hat keinen Zugriff auf den E-Key-Manager. Wende dich an die FSR-IT.'
            : 'Der E-Key-Manager ist gerade nicht erreichbar. Bitte später noch einmal versuchen.',
        );
        return of(null);
      }),
    );
  }

  /** Beim Neuladen kann das Access-Token abgelaufen sein, während die Sitzung noch gilt. */
  private erneuern(ergebnis: LoginResponse): Observable<LoginResponse> {
    return this.oidc.getRefreshToken().pipe(
      switchMap((token) => (token ? this.oidc.checkAuthIncludingServer().pipe(timeout(10_000)) : of(ergebnis))),
      catchError(() => {
        this.hinweis.set('Deine Sitzung ist abgelaufen. Bitte melde dich neu an.');
        return of({ ...ergebnis, errorMessage: undefined });
      }),
    );
  }

  anmelden(): void {
    this.oidc.preloadAuthWellKnownDocument().subscribe({
      next: () => this.oidc.authorize(),
      error: () => this.hinweis.set('Die Anmeldung ist gerade nicht erreichbar. E-Keys bitte auf Papier ausgeben und später nachtragen.'),
    });
  }

  abmelden(): void {
    this.benutzer.set(null);
    sessionStorage.removeItem(ZIEL);
    this.oidc
      .logoffAndRevokeTokens()
      .pipe(catchError(() => this.oidc.logoff()))
      .subscribe();
  }

  abgelaufen(): void {
    // Mehrere Anfragen können gleichzeitig scheitern, das Ziel merkt sich nur die erste.
    if (!this.benutzer()) {
      return;
    }
    this.benutzer.set(null);
    this.hinweis.set('Deine Sitzung ist abgelaufen. Bitte melde dich neu an.');
    this.merkeZiel(this.router.url);
    void this.router.navigateByUrl('/anmelden');
  }

  merkeZiel(url: string): void {
    sessionStorage.setItem(ZIEL, url);
  }
}
