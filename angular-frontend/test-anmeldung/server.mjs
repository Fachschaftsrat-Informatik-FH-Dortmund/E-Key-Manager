// Test-Anmeldung für die lokale Entwicklung, spielt Authentik nach. Jeder kommt ohne Passwort hinein.
// Liegt bewusst außerhalb von src/, der Build der Oberfläche kennt diese Datei nicht.
//
// Jeder Start erzeugt einen neuen Schlüssel, danach auch das Backend neu starten.
// TOKEN_SEKUNDEN=70 kürzt die Access-Token, um das Erneuern zu beobachten (Erneuerung 60 s vor Ablauf).
import { createHash, createSign, generateKeyPairSync, randomUUID } from 'node:crypto';
import { createServer } from 'node:http';

const PORT = 5090;
const HOST = `http://localhost:${PORT}`;
const ISSUER = `${HOST}/application/o/ekey-manager/`;
const REDIRECT = 'http://localhost:4200/';
const LAUFZEIT = Number(process.env.TOKEN_SEKUNDEN ?? 600);

const konten = {
  ausgabe: { sub: 'test-ausgabe', name: 'Theo Test', groups: ['ekey-ausgabe'] },
  admin: { sub: 'test-admin', name: 'Ada Test', groups: ['ekey-admin'] },
  gast: { sub: 'test-gast', name: 'Gast Test', groups: [] },
};

const { privateKey, publicKey } = generateKeyPairSync('rsa', { modulusLength: 2048 });
const kid = randomUUID();
const codes = new Map();
const refreshTokens = new Map();

const base64 = (wert) => Buffer.from(JSON.stringify(wert)).toString('base64url');
function jwt(inhalt) {
  const jetzt = Math.floor(Date.now() / 1000);
  const text = `${base64({ alg: 'RS256', typ: 'JWT', kid })}.${base64({
    iss: ISSUER, aud: 'ekey-manager', iat: jetzt, exp: jetzt + LAUFZEIT, ...inhalt,
  })}`;
  return `${text}.${createSign('RSA-SHA256').update(text).sign(privateKey, 'base64url')}`;
}

function ausstellen({ konto, nonce }) {
  const refresh_token = randomUUID();
  refreshTokens.set(refresh_token, { konto, nonce });
  const token = jwt({ ...konten[konto], nonce });
  return { access_token: token, id_token: token, refresh_token, token_type: 'Bearer', expires_in: LAUFZEIT };
}

function token(daten) {
  if (daten.get('grant_type') === 'refresh_token') {
    const sitzung = refreshTokens.get(daten.get('refresh_token'));
    refreshTokens.delete(daten.get('refresh_token'));
    return sitzung && ausstellen(sitzung);
  }
  const code = codes.get(daten.get('code'));
  codes.delete(daten.get('code'));
  const pruefwert = createHash('sha256').update(daten.get('code_verifier') ?? '').digest('base64url');
  return code?.challenge === pruefwert ? ausstellen(code) : undefined;
}

async function antworten(anfrage, antwort) {
  const url = new URL(anfrage.url, HOST);
  const json = (inhalt, status = 200) =>
    antwort.writeHead(status, { 'Content-Type': 'application/json' }).end(JSON.stringify(inhalt));
  const weiter = (ziel) => antwort.writeHead(302, { Location: ziel }).end();
  let body = '';
  for await (const teil of anfrage) body += teil;
  const daten = new URLSearchParams(body);

  antwort.setHeader('Access-Control-Allow-Origin', '*');
  antwort.setHeader('Access-Control-Allow-Headers', '*');
  if (anfrage.method === 'OPTIONS') return antwort.writeHead(204).end();

  switch (url.pathname) {
    case '/application/o/ekey-manager/.well-known/openid-configuration':
      return json({
        issuer: ISSUER,
        authorization_endpoint: `${HOST}/authorize`,
        token_endpoint: `${HOST}/token`,
        revocation_endpoint: `${HOST}/revoke`,
        end_session_endpoint: `${HOST}/end-session`,
        jwks_uri: `${HOST}/jwks`,
      });
    case '/jwks':
      return json({ keys: [{ ...publicKey.export({ format: 'jwk' }), kid, use: 'sig', alg: 'RS256' }] });
    case '/authorize': {
      const p = url.searchParams;
      if (p.get('redirect_uri') !== REDIRECT || p.get('code_challenge_method') !== 'S256') {
        return json({ error: 'invalid_request' }, 400);
      }
      const konto = p.get('konto');
      if (konten[konto]) {
        const code = randomUUID();
        codes.set(code, { konto, nonce: p.get('nonce'), challenge: p.get('code_challenge') });
        return weiter(`${REDIRECT}?${new URLSearchParams({ code, state: p.get('state') })}`);
      }
      const links = Object.keys(konten).map((k) => {
        p.set('konto', k);
        return `<li><a href="/authorize?${p.toString().replaceAll('&', '&amp;')}">${k}</a></li>`;
      });
      antwort.setHeader('Content-Type', 'text/html; charset=utf-8');
      return antwort.end(`<!doctype html><html lang="de"><title>Test-Anmeldung</title><h1>Test-Anmeldung</h1><ul>${links.join('')}</ul>`);
    }
    case '/token': {
      const ergebnis = token(daten);
      return ergebnis ? json(ergebnis) : json({ error: 'invalid_grant' }, 400);
    }
    case '/revoke':
      console.log(`Widerrufen: ${daten.get('token_type_hint')}, Refresh-Token bekannt: ${refreshTokens.delete(daten.get('token'))}`);
      return json({});
    case '/end-session':
      return weiter(REDIRECT);
    default:
      return json({ error: 'not_found' }, 404);
  }
}

createServer(antworten).listen(PORT, 'localhost', () => console.log(`Test-Anmeldung auf ${ISSUER}`));
