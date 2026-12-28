# Kamerasteuerung DeLuxe

**Android, iOS und Windows** · [Einrichtung, QR-Übertragung, Bedienung und Build](MOBIL.md)

Beide Anwendungen nutzen dieselbe Kamerabibliothek. Die folgende Anleitung bezieht sich auf Windows.
<img width="600" height="102" alt="Screenshot (1)" src="https://github.com/user-attachments/assets/4b4cfe15-6740-4ed2-b385-9a7c116540a3" />

Vereinfachte Steuerung von PTZ Kameras ohne lästige Fernbedienung

Gespeicherte Presets können angefahren werden, wodurch eine vereinfachte Bedienung bei Szenenwechsel möglich ist.
Das Programm ist ausgelegt und optimiert für den Einsatz von Zusammenkünften von Jehovas Zeugen.
Die Eingesetzte Kamera muss für das Anfahren von Positionen folgendes URL Format unterstützen:

"http://{ip}/cgi-bin/ptzctrl.cgi?ptzcmd&poscall&{position}"

Weitere Funktionein sind das An- und Ausschalten der Kamera, sowie die manuelle Steuerung der Kamera.

## Installation

Nach der Installation über den Microsoft Store findest du einen Eintrag in deinem Startmenü.

Nach dem Programmstart erscheint ein kleines Kamerasymbol in deiner Taskleiste.
Falls das Symbol erst mit klick auf die "weiteren Symbole" angezeigt wird, kannst du Einstellen das dieses Symbol direkt auf der Taskleiste angezeigt werden soll.
Gehe dazu auf 
- Taskleisteneinstellungen (Rechte Maustaste auf die Taskleiste)
- Andere Taskleistensymbole
- Kamerasteuerung DeLuxe -> dort den Eintrag auf On stellen.

## Einrichtung

Über das Kontextmenü des Taskleistensymbol (rechte Maustaste auf das Symbol) kannst du die Einstellungen öffnen.
* Trage die IP Adresse und den Port ein, über den die Kamera erreichbar ist.
* Konfiguriere dir die zehn Presets (0–9) mit passenden Namen und Symbol, die du nicht benötigst kannst du ausblenden.
* Speichere deine Einstellungen
  
<img width="617" height="882" alt="Screenshot (3)" src="https://github.com/user-attachments/assets/c003a72c-12c2-4823-82b3-26c29ea07645" /> 

# Bedienung
Mit einem klick auf das Taskleistensymbol öffnet sich die Oberfläche
Wähle die gewünschte Kameraeinstellung durch klicken auf das Symbol aus.

Die zuletzt erfolgreich übertragene Szene wird rot hervorgehoben. Die tatsächliche Position wird nicht zurückgelesen.
Je nach Einstellung schließt die Oberfläche nach 2 Sekunden von selber, oder sie bleibt offen bis du sie selber schließt. (Diese Einstellung kann angepasst werden).

## Neuigkeiten anzeigen

Bei Programmstart wird nach neuen Infos des Programm gesucht und angezeigt.
Dafür wird eine Verbindung zu der Datei https://github.com/thomasramm/KameraControl/blob/main/news.md aufgebaut