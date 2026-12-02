# CalTrack

Webanwendung zur Verwaltung von Messgeräten: Bestand, Ausleihe und Kalibrierung.
Ein Gerät mit abgelaufener oder nicht bestandener Kalibrierung kann nicht ausgeliehen werden.

![CI](https://github.com/Razafindriatsara/caltrack/actions/workflows/ci.yml/badge.svg)

**Stand:** Etappe 2 fertig. REST-API mit Anmeldung, drei Rollen, Ausleihe und Validierung. 39 Tests grün (19 Unit, 20 Integration gegen echte PostgreSQL).

## Technik

C# · .NET 10 · ASP.NET Core Minimal APIs · ASP.NET Core Identity · Entity Framework Core · PostgreSQL · FluentValidation · xUnit · Testcontainers · Docker · GitHub Actions · OpenAPI mit Scalar

## Aufbau

```
CalTrack.slnx
├── src/
│   ├── CalTrack.Domain          Geschäftsregeln: Gerät, Kalibrierung, Ausleihe. Keine Abhängigkeiten.
│   ├── CalTrack.Application     Anwendungsfälle (Services), DTOs, Validatoren, Rollen, Schnittstellen
│   ├── CalTrack.Infrastructure  EF Core, Identity-Tabellen, Repositories, Migrationen, Testdaten
│   └── CalTrack.Api             Endpunkte, Anmeldung, Fehlerbehandlung, Start der Anwendung
├── tests/
│   ├── CalTrack.Domain.Tests          Unit-Tests für die Regeln
│   └── CalTrack.Api.IntegrationTests  Tests der ganzen API mit echter Datenbank
├── docs/                        Lastenheft, User Stories, ER-Diagramm, Testkonzept
└── docker-compose.yml           PostgreSQL für die Entwicklung
```

Abhängigkeiten zeigen immer nach innen: Api → Application → Domain. Infrastructure setzt die Schnittstellen aus Application um.
Die Domain kennt weder Datenbank noch Web. Darum lassen sich die Regeln ohne Datenbank testen.

## Starten

Voraussetzungen: [.NET 10 SDK](https://dotnet.microsoft.com/download) und Docker Desktop.

```bash
# 1. Datenbank starten
docker compose up -d

# 2. API starten. Beim ersten Start legt sie die Tabellen an und füllt Beispieldaten ein.
dotnet run --project src/CalTrack.Api --launch-profile http
```

Dann im Browser öffnen:

| Adresse | Was |
| --- | --- |
| http://localhost:5275/scalar | API-Doku zum Ausprobieren |
| http://localhost:5275/health | Gesundheitscheck |
| http://localhost:5275/api/devices | Geräteliste als JSON |

Alternativ die Datei `src/CalTrack.Api/CalTrack.Api.http` in Visual Studio oder Rider öffnen. Erst eine Anmeldung senden, danach nutzen alle Anfragen das Token automatisch.

Tests: `dotnet test` (für die Integrationstests muss Docker laufen, siehe [docs/testkonzept.md](docs/testkonzept.md))

## Anmeldung und Rollen

Beim Start in der Entwicklung werden diese Testbenutzer angelegt. Passwort für alle: `CalTrack!2026` (steht in `appsettings.Development.json`, nur für die Entwicklung).

| E-Mail | Rolle | Darf |
| --- | --- | --- |
| admin@caltrack.local | Admin | alles, auch Rollen vergeben |
| laborleitung@caltrack.local | LabManager | Geräte, Gerätearten, Standorte, Kalibrierungen pflegen, alle Ausleihen sehen |
| mitarbeiter@caltrack.local | Employee | lesen, ausleihen, eigene Geräte zurückgeben |
| kollegin@caltrack.local | Employee | wie oben (zum Testen der Rückgabe-Regel) |

So geht es:

1. `POST /api/auth/login` mit `{ "email": "...", "password": "..." }` schicken.
2. Aus der Antwort `accessToken` kopieren. Es gilt eine Stunde.
3. Bei allen weiteren Anfragen mitschicken: `Authorization: Bearer <accessToken>`.
   In Scalar oben bei **Authentication** einfügen.

Neu registrierte Benutzer (`POST /api/auth/register`) haben noch keine Rolle und bekommen 403, bis ein Admin sie mit `PUT /api/users/{id}/role` freischaltet.

## Endpunkte

Rolle: **M** = alle Mitarbeitenden, **L** = Laborleitung und Admin, **A** = nur Admin, **–** = ohne Anmeldung.

| Methode | Adresse | Zweck | Rolle |
| --- | --- | --- | --- |
| POST | /api/auth/register, /api/auth/login, /api/auth/refresh | Registrieren, anmelden, Token erneuern | – |
| GET | /api/device-types | Alle Gerätearten | M |
| POST | /api/device-types | Geräteart anlegen | L |
| PUT | /api/device-types/{id}/interval | Kalibrierintervall ändern | L |
| GET | /api/locations | Alle Standorte | M |
| POST | /api/locations | Standort anlegen | L |
| GET | /api/devices?search=&status=&deviceTypeId=&locationId=&page=&pageSize= | Geräte suchen, filtern, blättern | M |
| GET | /api/devices/{id} | Details mit Kalibrierprotokoll und laufender Ausleihe | M |
| POST | /api/devices | Gerät anlegen | L |
| PUT | /api/devices/{id}/location | Standort ändern | L |
| POST | /api/devices/{id}/retire | Ausmustern | L |
| GET | /api/devices/{id}/availability | Darf es heute ausgeliehen werden? Mit Grund | M |
| GET | /api/devices/{id}/calibrations | Kalibrierprotokoll, neueste zuerst | M |
| POST | /api/devices/{id}/calibrations | Kalibrierung eintragen, Fälligkeit wird berechnet | L |
| POST | /api/devices/{id}/loan | Ausleihen (höchstens 90 Tage) | M |
| POST | /api/devices/{id}/return | Zurückgeben (eigene Ausleihe, Laborleitung alle) | M |
| GET | /api/loans/mine?openOnly= | Meine Ausleihen | M |
| GET | /api/loans?openOnly=&overdueOnly= | Alle Ausleihen, auch überfällige | L |
| GET | /api/users | Alle Benutzer mit Rolle | A |
| PUT | /api/users/{id}/role | Rolle setzen | A |

Fehler kommen einheitlich als ProblemDetails (RFC 9457):

| Status | Wann |
| --- | --- |
| 400 | Eingaben ungültig (mit allen Feldfehlern), Geschäftsregel verletzt oder ungültiges JSON |
| 401 | Nicht angemeldet oder Token abgelaufen |
| 403 | Angemeldet, aber die Rolle reicht nicht |
| 404 | Id unbekannt |
| 409 | Wert schon vorhanden, zum Beispiel Inventarnummer |

## Beispieldaten

Beim Start in der Entwicklung legt `DevelopmentSeeder` fünf Geräte an, sodass jeder Fall einmal vorkommt:

| Gerät | Zustand |
| --- | --- |
| INV-0001 | gültig kalibriert |
| INV-0002 | in 20 Tagen fällig |
| INV-0003 | Kalibrierung abgelaufen |
| INV-0004 | letzte Kalibrierung nicht bestanden |
| INV-0005 | noch nie kalibriert |

## Wichtigste Regeln

| Regel | Wo im Code |
| --- | --- |
| Nächste Fälligkeit = Kalibrierdatum + Intervall der Geräteart | `CalibrationRecord` |
| Gültig nur, wenn bestanden und Fälligkeit nicht vorbei | `CalibrationRecord.IsValidOn` |
| Ausleihe nur bei gültiger Kalibrierung bis zur geplanten Rückgabe | `Device.Lend` |
| Höchstens eine offene Ausleihe pro Gerät | `Device.CanBeLoanedOn` und eindeutiger Index in der Datenbank |
| Ausgeliehene Geräte können nicht ausgemustert werden | `Device.Retire` |

## Datenbank ändern (Migrationen)

Wenn sich eine Entität oder Konfiguration ändert, eine neue Migration anlegen:

```bash
dotnet tool restore
dotnet ef migrations add NameDerAenderung -p src/CalTrack.Infrastructure -s src/CalTrack.Api -o Persistence/Migrations
```

Beim nächsten Start der API wird sie automatisch angewendet.
Hinweis: Beim allerersten Start steht im Log einmal "Failed executing DbCommand" für `__EFMigrationsHistory`. Das ist normal, die Tabelle wird direkt danach angelegt.

## Konventionen

- Code, Klassen und Methoden auf Englisch (Industriestandard), Kommentare und Doku auf Deutsch.
- "Heute" wird immer als Parameter übergeben oder über `TimeProvider` geholt, nie über `DateTime.Now`. So sind Tests reproduzierbar.
- Eigenschaften haben `private set`. Änderungen laufen nur über Methoden, die die Regeln prüfen.
- Domain-Objekte gehen nie direkt nach außen. Die API gibt DTOs zurück.
- Zwei Prüfstufen: Validatoren prüfen die Eingabe (Pflichtfelder, Längen, Formate), die Domain prüft die Fachregeln.

## Fahrplan

- [x] Etappe 0: Anforderungen, Projektstruktur, Domain-Kern mit Tests
- [x] Etappe 1: EF Core, PostgreSQL, CRUD-API, Fehlerbehandlung, Beispieldaten
- [x] Etappe 2: Login und Rollen, Ausleihe-Endpunkte, Validierung, Integrationstests
- [ ] Etappe 3: Blazor-Oberfläche, Dashboard, Erinnerungsjob
- [ ] Etappe 4: Docker für die API, Deployment, Dokumentation
