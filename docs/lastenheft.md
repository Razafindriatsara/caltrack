# Lastenheft (light): CalTrack

## 1. Ausgangssituation (IST)

Ein Messtechnik-Labor mit etwa 150 Geräten verwaltet Bestand, Ausleihe und Kalibrierungen in einer Excel-Liste.

Probleme:

- Fällige Kalibrierungen werden zu spät bemerkt.
- Geräte mit abgelaufener Kalibrierung werden trotzdem ausgeliehen. Messergebnisse sind dann nicht verlässlich.
- Niemand sieht auf einen Blick, wer welches Gerät gerade hat.
- Mehrere Personen bearbeiten die Liste gleichzeitig. Änderungen gehen verloren.

## 2. Ziel (SOLL)

Eine Webanwendung, die

- alle Geräte mit Standort und Status zeigt,
- jede Kalibrierung speichert und die nächste Fälligkeit selbst berechnet,
- Ausleihen nur erlaubt, wenn das Gerät gültig kalibriert ist,
- fällige Kalibrierungen rechtzeitig meldet.

## 3. Zielgruppe und Rollen

| Rolle | Darf |
| --- | --- |
| Mitarbeitende | Geräte suchen, ausleihen, zurückgeben |
| Laborleitung | zusätzlich Kalibrierungen erfassen, Geräte anlegen und ändern |
| Admin | zusätzlich Benutzer und Rollen verwalten |

## 4. Muss-Kriterien

- M1: Geräte anlegen, ändern, suchen, filtern (Art, Standort, Status)
- M2: Kalibrierung erfassen; nächste Fälligkeit = Datum + Intervall der Geräteart
- M3: Ausleihe und Rückgabe; Sperre bei fehlender, nicht bestandener oder abgelaufener Kalibrierung
- M4: Anmeldung mit den drei Rollen
- M5: Dashboard mit fälligen und überfälligen Kalibrierungen und verliehenen Geräten

## 5. Soll-Kriterien

- S1: Täglicher Hinweis auf bald fällige Kalibrierungen (Standard: 30 Tage vorher)
- S2: CSV-Export und Import der Geräteliste
- S3: Änderungsprotokoll

## 6. Kann-Kriterien

- K1: Kalibrierzertifikat als PDF hochladen
- K2: KI-gestützte Suche in Zertifikaten

## 7. Abgrenzung

Nicht Teil des Projekts: Mandantenfähigkeit, mobile App, Anbindung an ein ERP-System.

## 8. Rahmenbedingungen

- Technik: C# mit .NET 10, ASP.NET Core, PostgreSQL, Docker
- Zeitraum: 07.12.2026 bis 25.04.2027
- Fachbegriffe in der Oberfläche auf Deutsch, Code und Bezeichner auf Englisch
