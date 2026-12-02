# ER-Diagramm

Tabellennamen in der Datenbank: devices, device_types, locations, calibration_records, loans.

GitHub zeigt dieses Diagramm automatisch als Bild an (Mermaid).

```mermaid
erDiagram
    DEVICE_TYPE ||--o{ DEVICE : "hat"
    LOCATION ||--o{ DEVICE : "steht in"
    DEVICE ||--o{ CALIBRATION_RECORD : "wird kalibriert"
    DEVICE ||--o{ LOAN : "wird ausgeliehen"
    USER ||--o{ LOAN : "leiht aus"

    DEVICE_TYPE {
        uuid Id PK
        string Name
        int CalibrationIntervalMonths
    }
    LOCATION {
        uuid Id PK
        string Building
        string Room
    }
    DEVICE {
        uuid Id PK
        string InventoryNumber UK
        string Name
        string Manufacturer
        string SerialNumber
        string Status "Available, OnLoan, Retired"
        uuid DeviceTypeId FK
        uuid LocationId FK
    }
    CALIBRATION_RECORD {
        uuid Id PK
        uuid DeviceId FK
        date CalibratedOn
        string Result "Passed, Failed"
        string Inspector
        date NextDueOn
    }
    LOAN {
        uuid Id PK
        uuid DeviceId FK
        string UserId FK
        date LoanedOn
        date PlannedReturnOn
        date ReturnedOn "leer = läuft noch"
    }
    USER {
        string Id PK
        string Email
        string Role
    }
```

## Erklärung

- Eine Geräteart hat viele Geräte. Ein Gerät hat genau eine Art.
- Ein Gerät hat viele Kalibrierungen. Gültig ist immer die neueste.
- Ein Gerät hat viele Ausleihen, aber höchstens eine offene (ReturnedOn ist leer).
- USER ist die Tabelle AspNetUsers von ASP.NET Core Identity (dazu AspNetRoles und AspNetUserRoles für die Rollen). Deshalb ist die Id ein Text.
- Status und Ergebnis stehen als Text in der Tabelle, damit sie auch ohne Code lesbar sind.
- Eindeutige Indizes: Inventarnummer, Name der Geräteart, Gebäude plus Raum, höchstens eine offene Ausleihe pro Gerät.
- `NextDueOn` wird gespeichert und nicht jedes Mal neu berechnet. So bleibt die Historie richtig, wenn sich das Intervall ändert.
