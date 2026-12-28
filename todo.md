# Kamerasteuerung DeLuxe – Prüfung und Verbesserungsvorschläge

Die kompakte Bedienung über die Taskleiste, die konfigurierbaren Szenen und die automatische Kamerasuche sind gute Grundlagen für den Einsatz bei Zusammenkünften. Die WPF- und C#-Basis kann bleiben. Vorrang hat die zuverlässige Steuerung im laufenden Betrieb.

## Umsetzungsstand

Die gemeinsame Bibliothek, die Windows-Erweiterungen und die eigenständige MAUI-App wurden umgesetzt. Details und verbleibende Gerätetests stehen in [MOBIL.md](MOBIL.md). Die Checkliste unten dokumentiert die ursprüngliche Prüfung. Abgehakte Punkte sind im Code umgesetzt. Die Abnahme an echter Hardware steht noch aus.

Die Kameraposition wird nicht zurückgelesen. Die Vorschau benötigt einen JPEG-Pfad. Ein zusätzliches PTZ-Protokoll wurde mangels Zielmodell noch nicht implementiert. Die Geräte kommunizieren unabhängig, ohne zentralen Server.

## Stand der ursprünglichen Prüfung

- Das WPF-Projekt ließ sich mit zwei Warnungen und ohne Fehler kompilieren.
- Zwei Fehler ließen sich in isolierten Tests reproduzieren. Bei ungültiger Kameraadresse wurde das Preset als aktiv markiert. Änderungen an IP-Adresse und Preset-Namen wirkten sich bereits vor dem Speichern auf die laufende Anwendung aus.
- Ein automatisiertes Testprojekt fehlt. Die Prüfung erfolgte ohne reale Kamera. Das Verhalten der Kamera bei Bewegung, Zoom und Stromversorgung ist noch praktisch zu testen.

## Etappe 1 – Stabilität

### Kamerabefehle und Rückmeldung

- [x] In [MainViewModel.cs](KameraSteuerungDeLuxe/Model/MainViewModel.cs#L112) die Szene erst nach erfolgreicher Übertragung markieren. Bei einem Fehler die Meldung sichtbar lassen und das Fenster nicht automatisch ausblenden.
- [x] In [HttpHelper.cs](KameraSteuerungDeLuxe/Core/HttpHelper.cs#L63) HTTP-Statuscodes prüfen und HTTP- und TCP-Fehler an die Oberfläche zurückgeben. Derzeit erscheinen Fehler nur in der Debug-Ausgabe.
- [x] Einen gemeinsamen `HttpClient` verwenden. Einen konfigurierbaren Timeout vorsehen und zunächst zwei Sekunden im lokalen Netz erproben.
- [x] HTTP-Port und TCP-Port getrennt konfigurieren und eindeutig beschriften. Der aktuelle Port gilt nur für Ein/Aus. Bewegung, Zoom und Presets verwenden standardmäßig HTTP-Port 80.
- [x] Bei schnellen Szenenwechseln verhindern, dass verspätete Antworten oder ältere Timer die aktuelle Anzeige überschreiben oder das Fenster zu früh ausblenden.
- [x] Verbindungsstatus und Befehlsstatus getrennt anzeigen. Eine erfolgreiche Übertragung bestätigt noch nicht, dass die Kamera ihre Zielposition erreicht hat. Falls die Kamera dies unterstützt, die tatsächliche Position abfragen.

| Anzeige | Bedeutung |
|---|---|
| Blau | Szene verfügbar |
| Orange | Übertragung läuft |
| Rot | Befehl erfolgreich übertragen |
| Warnsymbol mit Meldung | Übertragung fehlgeschlagen |

### Einstellungen und Datensicherung

- [x] Im [SettingsWindowViewModel](KameraSteuerungDeLuxe/Model/SettingsWindowViewModel.cs#L21) mit einer vollständigen Kopie der Einstellungen einschließlich aller Preset-Objekte arbeiten. Erst beim Speichern übernehmen. Abbrechen und Schließen müssen die Änderungen verwerfen.
- [ ] Prüfen, dass eine Kamerasuche nach dem Schließen des Dialogs die bisherige IP-Adresse nicht mehr verändern kann.
- [x] In [AppSettings.cs](KameraSteuerungDeLuxe/Core/AppSettings.cs#L60) zunächst in eine temporäre Datei schreiben, anschließend die bisherige XML-Datei sicher ersetzen und eine Sicherungskopie behalten.
- [x] Lade- und Speicherfehler sichtbar melden. Eine beschädigte Datei vor dem Überschreiben mit Standardwerten sichern.

### Manuelle Steuerung

- [x] In [ManualControlWindow.xaml.cs](KameraSteuerungDeLuxe/ManualControlWindow.xaml.cs#L29) eine laufende Bewegung auch bei Verlust der Mauserfassung, Fensterdeaktivierung und Schließen stoppen.
- [ ] Loslassen außerhalb des Fensters, Alt+Tab während einer Fahrt und Schließen bei gedrückter Taste testen.
- [x] Die derzeit doppelten Stoppbefehle überprüfen. Fehlgeschlagene Stopps gezielt behandeln und verhindern, dass ein verspäteter Stopp eine neue Fahrt unterbricht.
- [x] Das Zoomformat mit dem Kameramodell abgleichen. Derzeit nutzt die Oberfläche für Zoom und Zoomstopp `CameraMove()`, obwohl `CameraZoom()` mit anderer Parameterzahl vorhanden ist.

### Ein- und Ausschalten

- [x] In [MainViewModel.cs](KameraSteuerungDeLuxe/Model/MainViewModel.cs#L123) einen ausstehenden Ausschaltvorgang bei erneutem Einschalten abbrechen, etwa mit `CancellationToken`.
- [ ] Testfall mit konfiguriertem Ausschalt-Preset durchführen. Ausschalten, nach zwei Sekunden wieder einschalten und prüfen, dass nach fünf Sekunden kein alter Ausschaltbefehl mehr gesendet wird.
- [x] Nach dem Einschalten mit begrenzter Wartezeit prüfen, wann die Kamera bereit ist. Erst dann das Start-Preset senden.

### Weitere Maßnahmen

- [x] Mehrfachstart verhindern, damit keine konkurrierenden Instanzen Befehle senden oder Einstellungen überschreiben.
- [x] Compilerwarnung CS8602 in [ManualControlWindow.xaml.cs](KameraSteuerungDeLuxe/ManualControlWindow.xaml.cs#L93) zum möglichen Nullzugriff beheben.
- [x] Compilerwarnung CS0414 in [AppSettings.cs](KameraSteuerungDeLuxe/Core/AppSettings.cs#L50) durch Entfernen des ungenutzten Felds `AutostartRegistryPath` beheben.

## Etappe 2 – Bedienkomfort

| Vorschlag | Nutzen | Geschätzter Aufwand |
|---|---|---|
| Verbindung direkt in den Einstellungen testen | Fehler bei der Einrichtung früh erkennen | Gering |
| Zifferntasten für Szenen | Schnelle Szenenwechsel | Gering |
| Einstellungen exportieren und importieren | Rechnerwechsel und Sicherung vereinfachen | Gering |
| Zehn feste Szenen | Presets 0–9, unbenutzte Szenen ausblenden | Umgesetzt |
| Fensterposition beim Start prüfen | Fenster nach einem Monitorwechsel sichtbar halten | Gering |
| Szenen per Drag & Drop sortieren | Reihenfolge an den Ablauf anpassen | Mittel |

### Idee für die kompakte Oberfläche

```text
┌──────────────────────────────────────────────────────────┐
│ ● Kamera verbunden                       10.0.1.41    ⚙ │
│                                                          │
│  [Redner] [Nah] [Gespräch] [Leser] [Tisch] [Bühne]       │
│     1       2       3         4       5       6          │
│                                                          │
│  Letzte Auswahl · Redner          [Manuell] [Ein] [Aus]  │
└──────────────────────────────────────────────────────────┘
```

## Etappe 3 – Erweiterungen

- [x] Mehrere Kameras verwalten und zwischen ihnen wechseln. Aufwand voraussichtlich mittel.
- [x] Live-Vorschau zur Kontrolle des Bildausschnitts einbinden. Aufwand voraussichtlich mittel bis hoch.
- [x] Kamerapositionen direkt aus der Anwendung als Presets speichern, sofern das Gerät dies unterstützt. Aufwand voraussichtlich mittel.
- [ ] Weitere Kameramodelle und Steuerungsprotokolle bei Bedarf unterstützen.

## Programmstruktur und Tests

Die bestehende MVVM-Struktur schrittweise ausbauen. Kamerakommunikation, Gerätesuche, Einstellungen und Autostart als getrennte Dienste organisieren. Über `ICameraService` kann eine simulierte Kamera die Bedienlogik in automatisierten Tests prüfen.

```text
KameraSteuerungDeLuxe
├── Models
│   ├── Camera.cs
│   ├── CameraPreset.cs
│   └── AppSettings.cs
├── Services
│   ├── ICameraService.cs
│   ├── CameraService.cs
│   ├── CameraDiscoveryService.cs
│   ├── SettingsService.cs
│   └── AutostartService.cs
├── ViewModels
│   ├── MainViewModel.cs
│   ├── SettingsWindowViewModel.cs
│   └── ManualControlViewModel.cs
└── Views
    ├── MainWindow.xaml
    ├── SettingsWindow.xaml
    └── ManualControlWindow.xaml
```

- [x] Automatisierte Tests für fehlgeschlagene Befehle, schnelle Szenenwechsel, Abbrechen im Einstellungsdialog und gegenläufige Ein-/Ausschaltbefehle ergänzen.
- [ ] Bewegung, Zoom, Stopp und Einschaltverhalten abschließend an der realen Kamera prüfen.
