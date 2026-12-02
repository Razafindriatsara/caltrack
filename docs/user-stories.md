# User Stories

Format: Als *Rolle* möchte ich *Ziel*, damit *Nutzen*.
Jede Story bekommt später ein GitHub Issue mit derselben Nummer.

Erledigt (Etappe 1 und 2): US-01 bis US-08 und US-14. US-09 ist als API fertig (`GET /api/loans?overdueOnly=true`), die Oberfläche folgt in Etappe 3.

| Nr. | Story | Akzeptanzkriterien | Etappe |
| --- | --- | --- | --- |
| US-01 | Als Laborleitung möchte ich ein Gerät anlegen, damit es im Bestand erscheint. | Pflichtfelder: Inventarnummer, Bezeichnung, Hersteller, Seriennummer, Art, Standort. Inventarnummer ist eindeutig. | 1 |
| US-02 | Als Mitarbeitende möchte ich Geräte nach Art, Standort und Status filtern, damit ich schnell ein freies Gerät finde. | Filter lassen sich kombinieren. Ergebnis ist seitenweise. | 1 |
| US-03 | Als Laborleitung möchte ich eine Geräteart mit Kalibrierintervall anlegen, damit Fälligkeiten stimmen. | Intervall in Monaten, größer als 0. | 1 |
| US-04 | Als Laborleitung möchte ich eine Kalibrierung eintragen, damit die nächste Fälligkeit berechnet wird. | Datum nicht in der Zukunft. Fälligkeit = Datum + Intervall. | 1 |
| US-05 | Als Mitarbeitende möchte ich die Kalibrierhistorie eines Geräts sehen, damit ich weiß, wie zuverlässig es ist. | Liste neueste zuerst, mit Ergebnis und Prüfer. | 1 |
| US-06 | Als Mitarbeitende möchte ich mich anmelden, damit nur Berechtigte Geräte ausleihen. | Ohne Anmeldung kein Zugriff außer /health. | 2 |
| US-07 | Als Mitarbeitende möchte ich ein Gerät ausleihen, damit klar ist, wer es hat. | Nur bei gültiger Kalibrierung bis zur geplanten Rückgabe. Sonst Meldung mit Grund. | 2 |
| US-08 | Als Mitarbeitende möchte ich ein Gerät zurückgeben, damit es wieder frei ist. | Status wird "verfügbar". Rückgabedatum wird gespeichert. | 2 |
| US-09 | Als Laborleitung möchte ich überfällige Ausleihen sehen, damit ich nachfragen kann. | Offene Ausleihe nach geplantem Rückgabedatum. | 3 |
| US-10 | Als Laborleitung möchte ich ein Dashboard mit bald fälligen Kalibrierungen, damit ich Termine plane. | Warnfrist 30 Tage, einstellbar. | 3 |
| US-11 | Als Laborleitung möchte ich jeden Morgen eine E-Mail mit fälligen Kalibrierungen, damit ich nichts vergesse. | Versand täglich um 7 Uhr, nur wenn es Einträge gibt. | 3 |
| US-12 | Als Laborleitung möchte ich die Geräteliste als CSV exportieren, damit ich sie weitergeben kann. | Spalten wie in der Liste, UTF-8. | 3 |
| US-13 | Als Admin möchte ich sehen, wer was geändert hat, damit Fehler nachvollziehbar sind. | Zeitpunkt, Benutzer, Entität, alter und neuer Wert. | 3 |
| US-14 | Als Laborleitung möchte ich ein Gerät ausmustern, damit es nicht mehr ausgeliehen wird. | Nur wenn es nicht verliehen ist. | 1 |
