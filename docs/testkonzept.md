# Testkonzept

## Teststufen

| Stufe | Projekt | Was wird geprüft | Datenbank |
| --- | --- | --- | --- |
| Unit-Tests | `tests/CalTrack.Domain.Tests` | Geschäftsregeln der Domain: Fälligkeit, Gültigkeit, Ausleihsperre, Ausmustern | keine |
| Integrationstests | `tests/CalTrack.Api.IntegrationTests` | Die ganze API über HTTP: Anmeldung, Rollen, Validierung, Endpunkte, Speichern | echte PostgreSQL |

Integrationstests starten die echte API im Speicher (`WebApplicationFactory`). Die Datenbank kommt aus einem eigenen Docker-Container (Testcontainers). Die Uhr ist auf den 15.03.2027 festgelegt (`FakeTimeProvider`), damit die Ergebnisse jeden Tag gleich sind.

## Ausführen

```bash
dotnet test
```

Für die Integrationstests muss Docker laufen. Ohne Docker kann man eine leere Testdatenbank angeben. Sie wird dabei gelöscht und neu angelegt:

```powershell
$env:CALTRACK_TEST_DB = "Host=localhost;Port=5432;Database=caltrack_test;Username=caltrack;Password=caltrack_dev"
dotnet test
```

## Testfälle

### Unit-Tests (19)

| Bereich | Fall | Erwartung |
| --- | --- | --- |
| Kalibrierung | Datum + 12 Monate | Fälligkeit genau ein Jahr später |
| Kalibrierung | Datum in der Zukunft | Fehler |
| Kalibrierung | Am Fälligkeitstag / Tag danach | gültig / ungültig |
| Kalibrierung | Neueste ist „nicht bestanden“ | ungültig |
| Kalibrierung | Warnfrist 30 Tage (3 Fälle) | bald fällig ja/nein |
| Ausleihe | Kalibriert und frei | erlaubt, Status OnLoan |
| Ausleihe | Nie kalibriert / nicht bestanden / abgelaufen | gesperrt mit Grund |
| Ausleihe | Kalibrierung läuft vor Rückgabe ab | Fehler |
| Ausleihe | Zweimal ausleihen | Fehler |
| Rückgabe | Danach | Status Available |
| Rückgabe | Ohne Ausleihe | Fehler |
| Überfällig | Tag nach geplanter Rückgabe | überfällig |
| Ausmustern | Ausgeliehen / danach kalibrieren | Fehler |
| Pflichtfelder | Leer / Intervall 0 | Fehler |

### Integrationstests (20)

| Bereich | Fall | Erwartung |
| --- | --- | --- |
| Anmeldung | /health ohne Login | 200 |
| Anmeldung | Geräteliste ohne Login | 401 |
| Anmeldung | Falsches Passwort | 401 |
| Rollen | Mitarbeitende lesen / legen Gerät an | 200 / 403 |
| Rollen | Benutzerverwaltung als Laborleitung / Admin | 403 / 200 |
| Rollen | Neu registriert, dann Rolle durch Admin | erst 403, dann 200 |
| Rollen | Unbekannte Rolle | 400 |
| Geräte | Anlegen und suchen (Kleinschreibung) | gefunden, Kalibrierung gültig |
| Geräte | Doppelte Inventarnummer | 409 |
| Geräte | Mehrere ungültige Felder | 400 mit allen Feldfehlern |
| Geräte | Unbekannte Id | 404 |
| Kalibrierung | Eintragen | 201, Fälligkeit + 12 Monate |
| Kalibrierung | Datum in der Zukunft | 400 |
| Ausleihe | Ausleihen, Details, meine Liste, Rückgabe | Status wechselt OnLoan → Available |
| Ausleihe | Nie kalibriert | 400 mit Grund |
| Ausleihe | Zweite Person leiht dasselbe Gerät | 400 |
| Ausleihe | Kollegin gibt fremdes Gerät zurück / Laborleitung | 403 / 200 |
| Ausleihe | Länger als 90 Tage | 400 |
| Ausleihe | Uhr 10 Tage vor | erscheint als überfällig |
| Ausleihe | Mitarbeitende fragen alle Ausleihen ab | 403 |

## Testprotokoll

| Datum | Umgebung | Unit | Integration | Ergebnis |
| --- | --- | --- | --- | --- |
| 02.12.2026 | Linux, .NET 10.0.404, PostgreSQL 16 | 19/19 | 20/20 | bestanden |
