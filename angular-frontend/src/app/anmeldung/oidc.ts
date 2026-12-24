import { OpenIdConfiguration } from 'angular-auth-oidc-client';

import { environment } from '../../environments/environment';

/** Authorization Code mit PKCE. Token liegen im sessionStorage, dem Standard der Bibliothek. */
export const oidc: OpenIdConfiguration = {
  authority: environment.issuer,
  // Der Issuer endet auf /, die Bibliothek ergäbe sonst einen doppelten Schrägstrich.
  authWellknownEndpointUrl: `${environment.issuer}.well-known/openid-configuration`,
  clientId: 'ekey-manager',
  redirectUrl: `${window.location.origin}/`,
  postLogoutRedirectUri: `${window.location.origin}/`,
  scope: 'openid profile offline_access',
  responseType: 'code',
  // Nur die eigene API bekommt das Token, siehe docs/sicherheitskonzept.md.
  secureRoutes: ['/api/'],
  silentRenew: true,
  useRefreshToken: true,
  renewTimeBeforeTokenExpiresInSeconds: 60,
  // Im erneuerten ID-Token darf die Nonce fehlen.
  ignoreNonceAfterRefresh: true,
  // Name und Rolle liefert /api/ich.
  autoUserInfo: false,
  // Neue Anmeldung nach 12 Stunden, auch wenn die Sitzung in Authentik länger läuft.
  customParamsAuthRequest: { max_age: 12 * 60 * 60 },
  // Wohin es nach der Anmeldung geht, entscheidet AnmeldungService.
  triggerAuthorizationResultEvent: true,
};
