# CalTrack

Webanwendung zur Verwaltung von Messgeräten: Bestand, Ausleihe und Kalibrierung.
Ein Gerät mit abgelaufener oder nicht bestandener Kalibrierung kann nicht ausgeliehen werden.

![CI](https://github.com/Razafindriatsara/caltrack/actions/workflows/ci.yml/badge.svg)

**Stand:** Etappe 1 fertig. REST-API mit PostgreSQL für Geräte, Gerätearten, Standorte und Kalibrierungen. 19 Unit-Tests grün.

## Technik

C# · .NET 10 · ASP.NET Core Minimal APIs · Entity Framework Core · PostgreSQL · xUnit · Docker · GitHub Actions · OpenAPI mit Scalar

## Aufbau

```
CalTrack.slnx
├── src/
│   ├── CalTrack.Domain          Geschäftsregeln: Gerät, Kalibrierung, Ausleihe. Keine Abhängigkeiten.
│   ├── CalTrack.Application     Anwendungsfälle (Services), DTOs, Schnittstellen der Repositories
│   ├── CalTrack.Infrastructure  EF Core: DbContext, Tabellen, Repositories, Migrationen, Testdaten
│   └── CalTrack.Api             Endpunkte, Fehlerbehandlung, Start der Anwendung
├── tests/
│   └── CalTrack.Domain.Tests    Unit-Tests für die Regeln
├── docs/                        Lastenheft, User Stories, ER-Diagramm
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

Alternativ die Datei `src/CalTrack.Api/CalTrack.Api.http` in Visual Studio oder Rider öffnen und die Anfragen direkt senden.

Tests: `dotnet test`

## Endpunkte

| Methode | Adresse | Zweck |
| --- | --- | --- |
| GET | /api/device-types | Alle Gerätearten |
| POST | /api/device-types | Geräteart anlegen |
| PUT | /api/device-types/{id}/interval | Kalibrierintervall ändern |
| GET | /api/locations | Alle Standorte |
| POST | /api/locations | Standort anlegen |
| GET | /api/devices?search=&status=&deviceTypeId=&locationId=&page=&pageSize= | Geräte suchen, filtern, blättern |
| GET | /api/devices/{id} | Details mit Kalibrierprotokoll |
| POST | /api/devices | Gerät anlegen |
| PUT | /api/devices/{id}/location | Standort ändern |
| POST | /api/devices/{id}/retire | Ausmustern |
| GET | /api/devices/{id}/availability | Darf es heute ausgeliehen werden? Mit Grund |
| GET | /api/devices/{id}/calibrations | Kalibrierprotokoll, neueste zuerst |
| POST | /api/devices/{id}/calibrations | Kalibrierung eintragen, Fälligkeit wird berechnet |

Fehler kommen einheitlich als ProblemDetails (RFC 9457):

| Status | Wann |
| --- | --- |
| 400 | Geschäftsregel verletzt oder ungültiges JSON |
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

## Fahrplan

- [x] Etappe 0: Anforderungen, Projektstruktur, Domain-Kern mit Tests
- [x] Etappe 1: EF Core, PostgreSQL, CRUD-API, Fehlerbehandlung, Beispieldaten
- [ ] Etappe 2: Login und Rollen, Ausleihe-Endpunkte, Validierung, Integrationstests
- [ ] Etappe 3: Blazor-Oberfläche, Dashboard, Erinnerungsjob
- [ ] Etappe 4: Docker für die API, Deployment, Dokumentation
