# Anwendung in Authentik anlegen

Einmalig, durch einen Menschen mit Admin-Zugang zu `auth.fsrfb4.de`. Dauer etwa 15 Minuten.
Hintergrund: [Sicherheitskonzept](../docs/sicherheitskonzept.md). Feldnamen können je nach
Authentik-Version leicht abweichen.

## 1. Gruppen

*Directory → Groups → Create*, zweimal, Namen genau so:

- `ekey-ausgabe`: ansehen, ausleihen, zurücknehmen, sperren
- `ekey-admin`: zusätzlich entsperren und E-Keys verwalten. Admins brauchen nur diese Gruppe

Danach die FSR-Mitglieder zuordnen. Wer in keiner der Gruppen ist, kommt nicht hinein.

## 2. Anwendung und Provider

*Applications → Applications → Create with provider*

| Feld | Wert |
|---|---|
| Name / Slug | `E-Key-Manager` / `ekey-manager` |
| Provider | OAuth2/OpenID |
| Client type | `Public` |
| Client ID | `ekey-manager` (den vorgeschlagenen Wert ersetzen) |
| Grant types | nur `Authorization Code` und `Refresh Token` |
| Redirect URIs | `Strict`: `https://admin.ekey.fsrfb4.de/` |
| Signing Key | ein RSA-Zertifikat. Ohne Schlüssel lehnt der Dienst jedes Token ab |
| Access token validity | `minutes=10` |
| Refresh token validity | `hours=12` |
| Refresh token threshold | `seconds=1`. Bei `0` beginnen die 12 Stunden mit jeder Erneuerung neu |
| Scopes | `openid`, `profile`, `offline_access` |
| Include claims in id_token | an. Sonst fehlen die Gruppen auch im Access-Token |
| Issuer mode | `Each provider has a different issuer` |

Die Redirect-URI steht endgültig fest, wenn in Etappe 2 die neue Oberfläche kommt.

## 3. Zugang beschränken

In der Anwendung unter *Policy / Group / User Bindings* beide Gruppen eintragen, *Policy engine
mode* auf `any`. MFA für beide Gruppen verlangen: im Anmelde-Flow eine
*Authenticator Validation Stage* mit *Not configured action* `Force the user to configure an authenticator`,
deren Bindung per Gruppen-Policy nur für die beiden Gruppen gilt.

## 4. Dienst einstellen

Die Vorgaben in `appsettings.json` passen zu den Werten oben. Abweichungen kommen in die Env-Datei:

```sh
Authentik__Issuer=https://auth.fsrfb4.de/application/o/ekey-manager/
Authentik__Audience=ekey-manager
```

Der Schrägstrich am Ende des Issuers gehört dazu. Fehlt einer der Werte, startet der Dienst nicht.

## 5. Prüfen

```sh
curl -fsS https://auth.fsrfb4.de/application/o/ekey-manager/.well-known/openid-configuration
```

- `issuer` stimmt Zeichen für Zeichen mit `Authentik__Issuer` überein.
- Unter *Providers → ekey-manager → Preview* zeigt die Vorschau für ein FSR-Mitglied `groups` mit einer
  der beiden Gruppen und `name`.
- Ein Testkonto ohne Gruppe wird von Authentik abgewiesen.
- Sobald die Oberfläche steht: `/api/ich` liefert den eigenen Namen, ein Token der FB4-App bekommt 401.
