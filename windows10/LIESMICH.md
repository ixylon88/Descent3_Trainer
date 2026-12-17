# Descent 3 Savegame Editor · Windows 10 / 11

[English](README.md)

**Version 1.2.0.** Der Editor verwendet WPF und .NET Framework 4.8. Zum Bearbeiten von Spielständen sind weder Netzwerkzugriff noch Administratorrechte erforderlich. Zum Speichern werden Schreibrechte im Zielordner benötigt.

## Start und Verwendung

1. Das Windows-10/11-ZIP von [GitHub Releases](https://github.com/ixylon88/Descent3_Trainer/releases) vollständig entpacken und **D3SaveEditor.exe** starten. `D3SaveEditor.Core.dll` und `D3SaveEditor.exe.config` gehören in denselben Ordner. Der Unterordner `de` enthält die deutsche Übersetzung. Für einen Start aus dem Quelltext siehe [Quelltext und Neubau](#quelltext-und-neubau).
2. In Descent 3 zunächst einen Spielstand anlegen und das Spiel beenden.
3. Unter **Speicherstände** auf **Öffnen…** klicken. Descent 3 nennt die eigentlichen Speicherdateien üblicherweise `saveg000` bis `saveg007`, ohne Dateiendung, im Unterordner `savegame` des beschreibbaren Spielverzeichnisses. Eine Datei lässt sich auch in das Fenster ziehen oder als Startargument übergeben.
4. Gewünschte Werte und Häkchen einstellen. **Datei / Änderungen → Änderungen prüfen** zeigt die geplanten Änderungen.
5. **Speichern + Backup** ersetzt den geöffneten Spielstand und legt daneben eine datierte Sicherung an. Anschließend den Spielstand im Spiel neu laden.

**Kopie speichern…** legt stattdessen eine weitere Datei an. Der vorgeschlagene Name endet auf `.edited`. Damit Descent 3 diese Kopie als Slot anzeigt, muss sie im passenden Spielstandsordner unter einem Namen wie `saveg001` liegen. Vorhandene Dateien werden auch bei diesem Speichervorgang gesichert. `.cnt`-Dateien werden nicht verändert.

**Hilfe → Über** verlinkt die mitgelieferten Lizenztexte, die Hinweise zur
Herkunft und das GitHub-Repository.

Das Fenster lässt sich vergrößern, verkleinern und maximieren. Beim Start
passt es sich der Arbeitsfläche des jeweiligen Monitors an und lässt Platz
für die Taskleiste. Bei wenig Höhe kannst du im gewählten Reiter scrollen.
Auf sehr schmalen Bildschirmen erreichst du über eine horizontale
Bildlaufleiste die ganze Werkzeugleiste. Auf breiten Bildschirmen erhalten
Ordnerpfade und Änderungsbericht mehr Platz. Die **Max**-Knöpfe bleiben
direkt neben den Zahlenfeldern.

### Optionale Launcher-Animation

Für den Ball im Statusbereich werden die neun Original-BMPs
`Anim0.bmp` bis `Anim8.bmp` aus dem
[Descent-3-Launcher](https://github.com/DescentDevelopers/Descent3/tree/de4bebf5f2d2523261956d0f28603e426eb88c63/legacy/D3Launch/res)
lokal bereitgestellt. Die Dateien können direkt neben `D3SaveEditor.exe`
liegen. Beim lokalen Build werden sie aus `pics/` im Repo-Hauptordner in den
Ausgabeordner kopiert. Git ignoriert die Launcher-Grafiken. Das Release-ZIP
enthält sie ebenfalls nicht. Das Programmsymbol aus `pics/Startrail-Win10-11.ico`
wird auch ohne die Animation in `D3SaveEditor.exe` eingebettet.

Beim Start lädt der Editor alle neun Frames in den Speicher. Sind sie vollständig
und lesbar, wechselt der Ball alle 100 ms zum nächsten Frame und behält seine
ursprünglichen 64 × 64 Pixel. Bei einer unvollständigen oder unlesbaren Folge
bleibt der Ball ausgeblendet.

## Funktionen

| Bereich | Möglichkeiten |
|---|---|
| Primärwaffen | Alle zehn Waffen einzeln hinzufügen/entfernen; aktive Waffe wählen; Munition für Vauss, Mass Driver und Napalm bearbeiten |
| Sekundärwaffen | Alle zehn Waffen einzeln hinzufügen/entfernen; aktive Waffe und Stückzahlen von 0 bis 65.535 setzen |
| Versorgung | Schild und Energie setzen oder auf 200 maximieren; Nachbrennerladung setzen oder auf 5 Sekunden auffüllen |
| Effekte | God-Mode, Cloaked-Mode und Schnellfeuer aktivieren/deaktivieren. God-Mode und Tarnung verlängern |
| Ausrüstung | Nachbrenner-Kühler, Energie-Schild-Konverter und Quad-Laser zuweisen/entfernen |
| Gegenmaßnahmen | Bestand und aktive Gegenmaßnahme einstellen, vorhandene Gegenmaßnahmen bis zum Spiellimit auffüllen |
| Inventar / Schiffe | Spielerinventar ansehen, unterstützte Gegenstände bearbeiten, Schiffe freischalten und den Black Pyro für ein Briefing vormerken |
| Guide-Bot | Name, Funkmeldungen und Vorräte bei eindeutig erkanntem Skriptzustand bearbeiten |
| Karte | Gespeicherte Kartensichtbarkeit vollständig aufdecken; ohne Häkchen bleibt die gespeicherte Erkundung erhalten |
| Weitere Werte | Leben und Punktestand bearbeiten |
| Dateien | Änderungen prüfen, Kopie speichern, automatische Backups und Erkennung nachträglich veränderter Originaldateien |

Es muss mindestens eine bereits vorhandene Primärwaffe übrig bleiben. Wird eine gerade aktive Waffe entfernt, setzt der Editor bei Bedarf eine noch vorhandene Waffe als aktiv. Abgewählte Waffen erhalten in der Oberfläche Munition 0. Flare und unbekannte zusätzliche Besitzbits bleiben erhalten.

Die Bedienung des Reiters **Inventar / Schiffe** steht in der
[gemeinsamen Anleitung](../LIESMICH.md#inventar-gegenmaßnahmen-und-schiffsfreigaben).

Der Link unter der aktiven Primärwaffe öffnet den Reiter **Waffen-Mod**.
Wähle unter **Spielversion** für 1.4 und 1.5 den Spielordner. Der Praxistest
mit [1.5.0 bei c01ef38](https://github.com/DescentDevelopers/Descent3/commit/c01ef38bbaebec9a0d392be4bc6aaec82d09acef)
war erfolgreich. Frühe 1.6-Builds verwenden ebenfalls den Spielordner.
Ab [67244d9](https://github.com/DescentDevelopers/Descent3/pull/628) gilt
**AppData**. Im [Praxistest mit 1.6](https://github.com/ixylon88/Descent3_Trainer/issues/19)
lud das Spiel die Mod aus AppData. [`4f2bb09`](https://github.com/ixylon88/Descent3/commit/4f2bb095270b5b5280371fa6b671be965fe13f62)
baut auf [`4dce5f3`](https://github.com/DescentDevelopers/Descent3/commit/4dce5f3235f6df5b09093333affdb5cbf9316d40) aus `main` auf.
Zum Testen eines Laser-Ersatzes wähle das bearbeitete Schiff und den normalen
**Laser**. Bei aktivem **Superlaser** einmal `1` drücken.

Bei aktuellen Builds zeigt `Descent3.log` nach einem Start mit `-logfile`
unter `Welcome to Descent 3` und `Local dir` den Build und den lokalen Ordner.

Unter **Schiff bearbeiten…** findest du Laser-Ersatz, Quad-Salve,
Sekundärton sowie die Feuermuster der Primär- und Sekundärwaffen.
Für die Mikrowellenkanone kannst du das Original oder das Muster eines
anderen Schiffs wählen. Die Phoenix nutzt vier Ausgänge reihum, der Magnum
wechselt zwischen zwei Schüssen und einem Einzelschuss. Auch Dreifach-Fusion,
Doppel-Vauss, der Plasma-Rhythmus des Black Pyro und wechselnde Superlaser-Paare
sind bei passenden Vorlagen verfügbar.
**OK** aktualisiert die Übersicht. **Abbrechen** verwirft die Änderungen
im Dialog. Beim Magnum-AHT gibt es für
Erschütterungsgeschoß, Zielpeilgeschoß, Fragmentgeschoß und Napalmrakete
jeweils Einzelschüsse, Doppel- und Vierersalven. Bei den letzten drei sind
die Vierersalven experimentell. Die Kosten lassen sich je Muster einstellen.
Der Laser kann dabei unverändert bleiben.
Die dort [installierte GAM-Zusatzdatei](../LIESMICH.md#waffen-mod) lässt den
normalen Laser Sekundärgeschosse mit Schiffsenergie abfeuern.

## Was „maximieren“ bedeutet

**Max 200** setzt Schild und Energie auf das normale Maximum. **Voll (5 s)**
füllt den Nachbrenner normal auf. **Max 1 Mio** setzt den jeweiligen Wert auf
999.999.

**Munition:** Der Spielstand enthält die aktuellen Mengen, aber nicht die normalen Kapazitäten des Schiffs. Diese stehen in den proprietären Spieldaten. Deshalb sind zwei Varianten vorhanden:

- **Vorhandene: Schiffslimit** verwendet die tatsächlichen Schiffsgrenzen. Dafür **Schiffslimits laden…** wählen und `Table.gam`, `d3.hog` oder ein passendes HOG2-Missionsarchiv aus deiner Installation öffnen. Die Werte werden anhand des gespeicherten Schiffsnamens zugeordnet. Bei Mods müssen deren passende Definitionen geladen werden; später geladene Definitionen gleichen Namens überschreiben frühere.
- **Vorhandene: 65.535** setzt bewusst das technische Maximum eines vorzeichenlosen 16-Bit-Munitionszählers. Das sind **nicht** die normalen Spielgrenzen. Das Spiel kann die Menge beispielsweise bei einem Schiffswechsel wieder auf seine normalen Grenzen reduzieren.

Die einzelnen **Max**-Knöpfe verwenden geladene Schiffslimits; wenn für das Schiff keine Definition geladen ist, setzen sie 65.535. Die Oberfläche zeigt die verwendete Variante an. Maximiert wird nur Munition der bereits angehakten Waffen.

## God-Mode und Tarnung

Descent 3 speichert dafür ein Flag und eine Restdauer. Der Editor setzt beim Aktivieren **1.000.000.000 Sekunden**. Es ist keine Veränderung der Spiel-EXE und kein laufender Trainer. Levelwechsel, Missionen, Skripte oder das Spiel selbst können solche Effekte wieder aufheben.

Bereits gespeicherte endliche Power-up-Effekte bleiben beim bloßen Öffnen/Speichern einschließlich ihrer Restdauer erhalten. Zum Verlängern eines schon aktiven Effekts **Verlängern** anklicken. Die Tarnung wird im Effektblock des Spielerobjekts bearbeitet; God-Mode im Spielerblock. Quad-Laser werden sowohl im Inventar als auch an den beiden Laser-Waffenbatterien gesetzt.

## Spielstände und Mods verwalten

Beende das Spiel. Speichere offene Änderungen am betroffenen Slot oder lade die Originalwerte.

Windows merkt sich den Spielstandordner und den Spielordner getrennt.
Nach einem Neustart kannst du den vorgeschlagenen Ordner bestätigen oder
einen anderen wählen. Bei einem geöffneten Spielstand zeigt die Verwaltung
direkt dessen Ordner an.

**Schiffslimits laden…** und **Spielordner öffnen…** merken sich gemeinsam
den zuletzt erfolgreich verwendeten Ordner, auch nach einem Neustart.
Lädst du eine Mission aus `missions`, starten beide Dialoge dort. Der aktive
Spielordner, das Mod-Ziel und der Spielstandordner bleiben unverändert.
Fehlt der Ordner später, schlagen beide den zuletzt bestätigten Spielordner vor.

Oben stehen der Ordner des Spielstands und der Spielordner mit `d3.hog`.
Halte den Mauszeiger über einen gekürzten Pfad, um ihn vollständig zu lesen.
Die Auswahl von AppData ändert nur das Installationsziel der Mod.

- **Verwalten…** neben **Speichern + Backup** zeigt die `savegNNN`-Dateien
  und ihre Sicherungen im aktuellen Ordner. Ohne geöffneten Spielstand kannst
  du den Ordner direkt auswählen. Ein Ordnerwechsel ist im Fenster möglich.
  `.cnt`-Dateien und `.edited`-Kopien bleiben unberührt.
- Doppelklicke auf einen Spielstand oder ein Backup. Du kannst auch eine Zeile
  auswählen und neben **Schließen** auf **Öffnen** klicken. Die Liste schließt
  sich erst nach erfolgreichem Laden. Bei Abbruch oder einem Lesefehler bleiben
  der Entwurf und die Liste erhalten. Ein geöffnetes Backup lässt den aktiven
  Slot unverändert. Mit **Kopie speichern…** sicherst du Änderungen.
  **Wiederherstellen** aktiviert das Backup.
- Wähle im Reiter **Waffen-Mod** den Spielordner und das Installationsziel.
  **Mods verwalten…** zeigt die lose `extra.gam` an diesem Ort und ihre
  Sicherungen. HOG-Archive und anders benannte Exporte bleiben unberührt.
  Beim Wechsel lädt der Editor die Mod-Einstellungen neu. Exportiere einen
  Entwurf vorher, wenn du ihn behalten möchtest.
- **Deaktivieren** oder **Mod-Datei deinstallieren** benennt die aktive
  Datei in ein Backup um. Zum Deinstallieren muss am Installationsziel eine
  lesbare `extra.gam` mit mindestens einem unterstützten Schiff liegen.
  **Mods verwalten…** bleibt auch ohne gültige Mod verfügbar.
  Wähle genau eine Sicherung und klicke auf
  **Wiederherstellen**. Die Sicherung erhält ihren ursprünglichen Namen.
  Die bisher aktive Datei wird zum neuen Backup. Der Editor erkennt
  `saveg000.bak-20261024-203000-123-a1b2c3` und das Win98-Format
  `saveg000.bak-20261024-210000-0`.
- **In den Papierkorb** verschiebt die Auswahl, auch aktive Dateien.
  Mit Strg oder Umschalt kannst du mehrere Zeilen wählen. **Backups aufräumen**
  verschiebt unabhängig von der Auswahl **alle** angezeigten Backups, auch
  die letzte Kopie eines deaktivierten Spielstands oder einer Mod.
  Aktive Dateien bleiben beim Aufräumen erhalten. Prüfe die Rückfrage.
  Für den Papierkorb ist ein lokales Festplattenlaufwerk mit funktionierendem
  Windows-Papierkorb erforderlich. Bei einem Fehler hält der Editor an und
  aktualisiert die Liste. Bereits verschobene Dateien bleiben im Papierkorb.

## Kompatibilität und Prüfstand

Entwickelt anhand des von dir genannten [Descent-3-Quelltexts](https://github.com/DescentDevelopers/Descent3), festgehalten auf Commit `76049bb32d0a391ab35aedcd0716073c1e64d72a` vom 23.10.2026.

Unterstützt werden das dort beschriebene Little-Endian-Speicherformat **0, 1 und 2** und die bekannten Windows-Spielerstrukturen mit **496 Byte (32-Bit)** oder **536 Byte (64-Bit)**. Das ist keine Konvertierung zwischen Spielversionen oder Prozessorarchitekturen: Der bearbeitete Spielstand behält sein ursprüngliches Layout. Andere Builds und nicht eindeutig erkennbare Strukturen werden abgelehnt.

Der Editor wurde vom Projektinhaber mit echten Spielständen erprobt. Die automatisierten Daten- und WPF-Tests verwenden synthetische Dateien; sie decken nicht jede Mission, jede Modifikation und jeden Spielbuild ab. Details stehen in [`TESTS.md`](TESTS.md).

Der Quelltext beschreibt das Speicherformat, ersetzt aber keinen vollständigen Levelzustand mit Mission, Objekten und Skripten. Deshalb erzeugt dieser Editor keinen komplett neuen, spielbaren Spielstand aus dem Nichts. Du benötigst zum Verwenden später eine im Spiel gespeicherte Datei.

## Quelltext und Neubau

In Visual Studio 2022 oder neuer [`D3SaveEditor.sln`](D3SaveEditor.sln) öffnen
und das Projekt **D3SaveEditor.Gui** mit **F5** starten. Im Visual Studio Installer
werden die Workload **.NET-Desktopentwicklung** und das **.NET Framework 4.8-Zielpaket** benötigt.

| Projekt | Aufgaben |
| --- | --- |
| `D3SaveEditor.Gui` | WPF-Fenster in `MainView.xaml`, Bedienlogik in `MainView.xaml.cs`, Dialoge und Programmstart |
| `D3SaveEditor.Core` | Spielstandformat, Änderungen, Dateizugriff und Backups. [`ShipLimits.cs`](D3SaveEditor.Core/ShipLimits.cs) ist unser Leser für GAM-Tabellen und HOG2-Archive. [`WeaponMod.cs`](D3SaveEditor.Core/WeaponMod.cs) nutzt ihn für den Export der bearbeiteten Schiffsdefinitionen. |
| `D3SaveEditor.Tests` | Datentests und WPF-Oberflächentest im Visual-Studio-Test-Explorer |

Die Eigenschaft `Version` in `D3SaveEditor.Gui/D3SaveEditor.Gui.csproj` legt die Produktversion und die Anzeige neben der Sprachauswahl fest.

Der WPF-Dienst `LocalizationService` liest die Oberflächentexte aus `UiStrings.resx`
und `UiStrings.de.resx`. Beim Sprachwechsel aktualisiert WPF die gebundenen Texte
über `INotifyPropertyChanged`. `Messages.resx` und `Messages.de.resx` enthalten
Meldungen für die Validierung und Änderungsübersicht im Editor sowie die Namen
für Waffen und Gegenmaßnahmen. Descent 3 verwendet seine eigenen Sprachdateien.
Englisch ist die neutrale Sprache. Bei deutscher Windows-Oberflächensprache
startet der Editor auf Deutsch.

`build-windows10.cmd` im Repo-Hauptordner baut unter Windows mit dem .NET SDK die
Release-Konfiguration des Editors. `test-windows10.cmd` baut und startet das Testprojekt.
Die Programmdateien liegen in `D3SaveEditor.Gui/bin/Debug/net48` oder
`D3SaveEditor.Gui/bin/Release/net48`. Das Testprojekt verwendet MSTest über NuGet.

Lizenz: **GPL-3.0-or-later**, siehe `LICENSE`. Es werden keine proprietären Spielinhalte mitgeliefert. Die Formatgrundlage und die übernommenen C++-Deklarationen stammen aus Descent 3, Copyright (C) 2024 Parallax Software. Dieses Projekt ist ein eigenständiger Editor und keine offizielle Veröffentlichung der Descent-Entwickler.
