import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, inject, provideAppInitializer, provideZoneChangeDetection } from '@angular/core';
import { provideRouter } from '@angular/router';
import { authInterceptor, provideAuth } from 'angular-auth-oidc-client';

import { AnmeldungService } from './anmeldung/anmeldung.service';
import { oidc } from './anmeldung/oidc';
import { sitzungInterceptor } from './anmeldung/sitzung.interceptor';
import { routes } from './app.routes';

export const appConfig: ApplicationConfig = {
  providers: [
    provideZoneChangeDetection(),
    provideRouter(routes),
    provideHttpClient(withInterceptors([authInterceptor(), sitzungInterceptor])),
    provideAuth({ config: oidc }),
    provideAppInitializer(() => inject(AnmeldungService).starten()),
  ],
};
