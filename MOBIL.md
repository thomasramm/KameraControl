# Kamerasteuerung DeLuxe für Android und iOS

Das Handy kommuniziert direkt über das lokale Netzwerk mit der PTZ-Kamera. Es benötigt weder einen PC noch ein Konto. Befehle und die zuletzt gewählte Szene werden pro Gerät verwaltet. Bei mehreren Bedienern kann ein zweites Gerät jederzeit die Kameraposition ändern.

## Pixel 7 in Visual Studio

Bei langsamer Darstellung den Emulator `pixel_7_-_api_36_0` vollständig starten und im Projektordner in PowerShell `.\Pixel7.ps1` ausführen. Android rendert dann mit 720 × 1600 Pixeln bei 280 dpi. Die logische Fläche bleibt gleich. Die Änderung gilt für alle Apps in diesem Emulator und bleibt über Neustarts hinweg erhalten.

Mit `.\Pixel7.ps1 -Reset` wieder auf 1080 × 2400 Pixel bei 420 dpi zurückstellen. Das Skript überspringt USB-Geräte und andere Emulatoren.

## Einrichten

1. Handy mit dem Kamera-Netz verbinden. Unter iOS lokalen Netzwerkzugriff erlauben.
2. Unter **Einstellungen** IP-Adresse und Ports eintragen. Alternativ **Kamera suchen** ausprobieren. Wenn das Netzwerk Multicast blockiert oder iOS die Suche einschränkt, die IP manuell eintragen.
3. **Verbindung testen** prüft, ob der HTTP-Port Verbindungen annimmt. Die Anzeige im Bedienfeld aktualisiert sich alle 15 Sekunden. Sie bestätigt weder Kameramodell noch Bildausschnitt.
4. Für jede Taste (0-9) können ein Name und ein Bild angezeigt werden. Ein Klick auf das Bild öffnet eine Galerie. Der Schalter blendet die Szene auf der Hauptseite ein oder aus. Ausgeblendete Szenen bleiben erhalten und lassen sich wieder einschalten.
5. Speichern und zuerst eine bereits eingerichtete Taste testen. **Speichern** in der manuellen Steuerung überschreibt nach Bestätigung eine Position auf kompatiblen Kameras. Vor dem ersten Einsatz mit einer freien Nummer testen.
6. **Sortieren** einschalten. Den Griff mit den drei Linien gedrückt halten und auf den gewünschten Listenplatz ziehen. Dabei zieht die Preset-Nummer mit der Szene um. Auf Windows am Szenenbild ziehen. Mit **Speichern** übernehmen oder mit **Abbrechen** verwerfen.

### Einstellungen übertragen

Am Windows PC unter **Einstellungen → QR Code anzeigen** den Code öffnen. Auf dem Handy **Einstellungen → QR scannen** wählen, den Kamerazugriff erlauben und den gesamten Code ins Bild nehmen. Danach die übernommenen Daten prüfen und speichern.

## Bedienung und Grenzen

- Orange bedeutet Übertragung, Rot den zuletzt erfolgreich gesendeten Szenenbefehl. Die tatsächliche Position wird nicht ausgelesen. 
- Richtung oder Zoom gedrückt halten, zum Stoppen loslassen. Die mobile Bedienung begrenzt einen Tastendruck zusätzlich auf rund zehn Sekunden. Bei Netzverlust kann ein Stopp die Kamera nicht erreichen.
- Unter **Kameravorschau** auf **Vorschau automatisch erkennen** tippen. Die App prüft acht Pfade an der eingetragenen Kamera und zeigt den ersten lesbaren JPEG-Treffer. Alternativ einen Pfad mit führendem Schrägstrich eintragen und **Pfad testen** wählen. Mit **Speichern** übernehmen. Ein leerer Pfad blendet **Bild** aus.
- Die Vorschau lädt höchstens zwei JPEG-Einzelbilder pro Sekunde mit jeweils maximal 8 MiB. RTSP, MJPEG-Streams und Anmeldedialoge werden nicht unterstützt.
- HTTP-CGI für PTZ, Zoom, poscall und posset, binäre VISCA-Befehle über TCP für Ein/Aus. ONVIF dient der Suche. Nummernbereich, Zoomsyntax und Speicherbefehl vor Ort prüfen.
- HTTP und TCP werden unverschlüsselt verwendet. Nur im vertrauenswürdigen Kamera-Netz betreiben. Android erlaubt in dieser App Klartext-HTTP für wechselnde Kameraadressen. Die App benötigt keine eingehenden Portfreigaben.
