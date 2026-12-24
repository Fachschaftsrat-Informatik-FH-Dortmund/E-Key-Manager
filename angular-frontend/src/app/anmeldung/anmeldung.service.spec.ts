import { Location } from '@angular/common';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { LoginResponse, OidcSecurityService } from 'angular-auth-oidc-client';
import { BehaviorSubject, of, throwError } from 'rxjs';
import type { Mock } from 'vitest';

import { nurAngemeldet } from './anmeldung.guard';
import { AnmeldungService } from './anmeldung.service';
import { sitzungInterceptor } from './sitzung.interceptor';

@Component({ template: 'Leerseite' })
class Leerseite {}

describe('Anmeldung', () => {
  const angemeldet = { isAuthenticated: true } as LoginResponse;
  let oidc: Record<'checkAuth' | 'checkAuthIncludingServer' | 'getRefreshToken' | 'authorize' | 'preloadAuthWellKnownDocument' | 'logoffAndRevokeTokens' | 'logoff', Mock>;
  let status: BehaviorSubject<{ isAuthenticated: boolean }>;
  let http: HttpTestingController;
  let service: AnmeldungService;

  beforeEach(() => {
    sessionStorage.clear();
    status = new BehaviorSubject<{ isAuthenticated: boolean }>({ isAuthenticated: false });
    oidc = {
      checkAuth: vi.fn(() => of(angemeldet)),
      checkAuthIncludingServer: vi.fn(),
      getRefreshToken: vi.fn(() => of('')),
      authorize: vi.fn(),
      preloadAuthWellKnownDocument: vi.fn(),
      logoffAndRevokeTokens: vi.fn(),
      logoff: vi.fn(() => of(null)),
    };
    TestBed.configureTestingModule({
      providers: [
        { provide: OidcSecurityService, useValue: { ...oidc, isAuthenticated$: status } },
        provideHttpClient(withInterceptors([sitzungInterceptor])),
        provideHttpClientTesting(),
        provideRouter([
          { path: 'anmelden', component: Leerseite },
          { path: 'ausleihe', component: Leerseite, canActivate: [nurAngemeldet] },
        ]),
      ],
    });
    http = TestBed.inject(HttpTestingController);
    service = TestBed.inject(AnmeldungService);
  });

  function starten(antwort: object | null, optionen?: { status: number; statusText: string }): void {
    service.starten().subscribe();
    http.expectOne('/api/ich').flush(antwort, optionen);
  }

  it('übernimmt Name und Rolle vom Backend', () => {
    starten({ name: 'Ada Test', admin: true });

    expect(service.benutzer()).toEqual({ name: 'Ada Test', admin: true });
    expect(service.hinweis()).toBeNull();
  });

  it('erneuert beim Neuladen ein abgelaufenes Token', () => {
    oidc.checkAuth.mockReturnValue(of({ isAuthenticated: false } as LoginResponse));
    oidc.getRefreshToken.mockReturnValue(of('refresh'));
    oidc.checkAuthIncludingServer.mockReturnValue(of(angemeldet));

    starten({ name: 'Theo Test', admin: false });

    expect(service.benutzer()?.name).toBe('Theo Test');
  });

  it('verlangt eine neue Anmeldung, wenn das Erneuern beim Neuladen scheitert', () => {
    oidc.checkAuth.mockReturnValue(of({ isAuthenticated: false } as LoginResponse));
    oidc.getRefreshToken.mockReturnValue(of('refresh'));
    oidc.checkAuthIncludingServer.mockReturnValue(throwError(() => new Error('abgelaufen')));

    service.starten().subscribe();

    expect(service.benutzer()).toBeNull();
    expect(service.hinweis()).toContain('abgelaufen');
  });

  it('lässt Konten ohne Gruppe nicht hinein und sagt warum', () => {
    starten(null, { status: 403, statusText: 'Forbidden' });

    expect(service.benutzer()).toBeNull();
    expect(service.hinweis()).toContain('keinen Zugriff');
    expect(service.ohneZugriff()).toBe(true);
  });

  it('startet auch ohne erreichbares Backend', () => {
    starten(null, { status: 502, statusText: 'Bad Gateway' });

    expect(service.benutzer()).toBeNull();
    expect(service.hinweis()).toContain('nicht erreichbar');
    expect(service.ohneZugriff()).toBe(false);
  });

  it('schickt ohne Anmeldung zur Anmeldeseite und danach zurück zum Ziel', async () => {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/ausleihe');
    expect(TestBed.inject(Router).url).toBe('/anmelden');

    starten({ name: 'Theo Test', admin: false });

    // Die Anwendung startet nach der Anmeldung neu, ihre erste Navigation folgt dieser Adresse.
    expect(TestBed.inject(Location).path()).toBe('/ausleihe');
    expect(sessionStorage.length).toBe(0);
  });

  it('beendet die Sitzung, wenn die API das Token ablehnt', async () => {
    starten({ name: 'Theo Test', admin: false });

    TestBed.inject(HttpClient).get('/api/ekeys').subscribe({ error: () => undefined });
    http.expectOne('/api/ekeys').flush(null, { status: 401, statusText: 'Unauthorized' });
    await TestBed.inject(Router).navigateByUrl('/anmelden');

    expect(service.benutzer()).toBeNull();
    expect(service.hinweis()).toContain('abgelaufen');
  });

  it('beendet die Sitzung, wenn das Token nicht mehr erneuert werden kann', () => {
    starten({ name: 'Theo Test', admin: false });
    status.next({ isAuthenticated: true });
    expect(service.benutzer()).not.toBeNull();

    status.next({ isAuthenticated: false });

    expect(service.benutzer()).toBeNull();
    expect(service.hinweis()).toContain('abgelaufen');
  });

  it('widerruft beim Abmelden und meldet auch ab, wenn der Widerruf scheitert', () => {
    starten({ name: 'Theo Test', admin: false });
    oidc.logoffAndRevokeTokens.mockReturnValue(throwError(() => new Error('Widerruf')));

    service.abmelden();

    expect(service.benutzer()).toBeNull();
    expect(service.hinweis()).toBeNull();
    expect(oidc.logoff).toHaveBeenCalledTimes(1);
  });

  it('verweist auf Papier, wenn Authentik ausfällt', () => {
    oidc.preloadAuthWellKnownDocument.mockReturnValue(throwError(() => new Error('weg')));

    service.anmelden();

    expect(oidc.authorize).not.toHaveBeenCalled();
    expect(service.hinweis()).toContain('Papier');
  });
});
