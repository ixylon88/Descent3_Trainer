# Descent 3 Savegame Editor für Windows 98

[English](README.md)

**Version 1.2.0, Grundlage `d3-historical`.**

`D3EDIT98.EXE` ist eine eigenständige, native 32-Bit-Win32-Anwendung mit deutschen und englischen Beschriftungen. Sie braucht **kein .NET, MFC, KernelEx oder zusätzliches Visual-C++-Laufzeitpaket**. Es werden ausschließlich klassische Windows-Systembibliotheken importiert. Die Oberfläche ist für **800 × 600 oder größer** ausgelegt.

Die EXE wurde gezielt für den klassischen Windows-Loader gebaut. Sie nutzt PE32/x86, Betriebssystem- und Subsystemversion 4.0, ANSI-APIs und einen eigenen Programmeinstieg ohne CRT.

## Verwenden

1. Das Windows-98-ZIP von [GitHub Releases](https://github.com/ixylon88/Descent3_Trainer/releases) vollständig entpacken und `D3EDIT98.EXE` auf dem Windows-98-Rechner starten. Eine Installation ist nicht nötig. Zum Selbstbauen siehe [Weiterarbeiten und Neubau](#weiterarbeiten-und-neubau). [`LIESMICH.TXT`](LIESMICH.TXT) enthält die Kurzanleitung.
2. In Descent 3 einen Spielstand anlegen und das Spiel beenden.
3. **Öffnen...** wählen und eine Datei wie `saveg000` bis `saveg007` im Ordner `savegame` öffnen. Diese Dateien haben normalerweise keine Endung.
4. Werte und Häkchen einstellen. **Datei / Prüfung → Änderungen prüfen** zeigt die geplante Ausgabe. Dabei wird sie erneut eingelesen und geprüft.
5. **Speichern + Backup** wählen und anschließend den Spielstand im Spiel neu laden.

**Kopie speichern…** erzeugt stattdessen eine weitere Datei, vorgeschlagen mit der Endung `.edited`. Damit Descent 3 sie als Slot anzeigt, muss sie im Spielstandsordner unter einem passenden Slotnamen wie `saveg001` liegen. Die `.cnt`-Begleitdateien werden nicht geändert.

Windows 98 verwendet hier ANSI-Dateipfade. Verwendet werden maximal 200 Zeichen für den vollständigen Zielpfad, damit Platz für Backupnamen bleibt. Unterstützt werden Spielstände bis 32 MiB. Ein kurzer Pfad wie `C:\D3\savegame\saveg000` vermeidet Probleme mit langen Pfaden.

**Hilfe → Über** öffnet die mitgelieferten Lizenztexte und Herkunftshinweise
in Notepad und verlinkt das GitHub-Repository. Spielstände lassen sich
offline bearbeiten.

## Funktionen

| Bereich | Bearbeitungsmöglichkeiten |
|---|---|
| Primärwaffen | Alle zehn Waffen an-/abwählen, aktive Waffe bestimmen; gespeicherte Munitionszähler für Vauss, Mass Driver und Napalm setzen |
| Sekundärwaffen | Alle zehn Waffen an-/abwählen, aktive Waffe und Stückzahlen von 0 bis 65.535 setzen |
| Versorgung | Schild und Energie setzen oder jeweils auf 200 maximieren; Nachbrenner auf 5 Sekunden auffüllen |
| Effekte | God-Mode, Cloaked-Mode und Schnellfeuer aktivieren/deaktivieren. God-Mode und Tarnung verlängern |
| Ausrüstung | Nachbrenner-Kühler, Energie-Schild-Konverter und Quad-Laser hinzufügen/entfernen |
| Gegenmaßnahmen | Bestand und aktive Gegenmaßnahme einstellen, vorhandene Gegenmaßnahmen bis zum Spiellimit auffüllen |
| Inventar / Schiffe | Spielerinventar ansehen, unterstützte Gegenstände bearbeiten, Schiffe freischalten und den Black Pyro für ein Briefing vormerken |
| Guide-Bot | Name, Funkmeldungen und Vorräte bei eindeutig erkanntem Skriptzustand bearbeiten |
| Karte | Gespeicherte Kartensichtbarkeit vollständig aufdecken |
| Weitere Werte | Leben und Punktestand ändern |
| Dateiverwaltung | Ausgabe prüfen, Kopie schreiben, Original sichern, nachträglich geändertes Original erkennen |

Eine vorhandene letzte Primärwaffe kann nicht entfernt werden. **Keine Sekundärwaffe** entfernt sämtliche Sekundärwaffen samt Munition. Abgewählte Waffen erhalten in der Oberfläche Munition 0. Aktive Waffen werden bei Bedarf auf vorhandene Waffen zurückgesetzt. Flare, zusätzliche Besitzbits und die sonstigen Daten bleiben erhalten.

**Keine Gegenmaßnahme** leert den bearbeitbaren Bestand. Bei leerem Inventar
zeigt die Auswahlliste diesen Eintrag an. Zusätzliche Gegenmaßnahmen im
Spielstand bleiben erhalten. Der Editor wählt bei Bedarf einen verbliebenen
Eintrag aus.

Die Bedienung des Reiters **Inventar / Schiffe** steht in der
[gemeinsamen Anleitung](../LIESMICH.md#inventar-gegenmaßnahmen-und-schiffsfreigaben).

Der Link unter der aktiven Primärwaffe öffnet den Reiter **Waffen-Mod**.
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

## Maximale Vorräte

**Max 200** setzt Schild und Energie auf das normale Maximum. **Voll (5 s)**
füllt den Nachbrenner normal auf. **Max 1 Mio** setzt den jeweiligen Wert auf
999.999.

Die normalen Kapazitäten stehen in den Spieldaten, nicht im Spielstand und nicht als vollständige Liste im Quelltext. **Schiffslimits laden…** liest sie aus `Table.gam`, `d3.hog` oder einem HOG2-Missionsarchiv anhand des gespeicherten Schiffsnamens. Bei Mods die passenden Moddaten verwenden; später geladene Definitionen ersetzen frühere für das gewählte Schiff.

- **Vorhandene: Schiffslimit** füllt nur bereits vorhandene Waffen bis zu den geladenen normalen Schiffsgrenzen auf.
- **Vorhandene: 65.535** setzt ausdrücklich das technische Speichermaximum. Dies sind nicht die normalen Spielgrenzen. Das Spiel kann solche Mengen bei einem Schiffswechsel wieder begrenzen.
- Die einzelnen **Max**-Knöpfe verwenden geladene Schiffsgrenzen, sonst 65.535. Die verwendete Variante steht unter der Waffenliste.

Es werden die direkt gespeicherten Munitionszähler bearbeitet. Neue Ausrüstungsgegenstände erhalten generische Namen; ihre Spielsymbole und lokalisierten Beschreibungen werden nicht aus proprietären Spieldaten rekonstruiert.

## God-Mode, Tarnung und Ausrüstung

Unverwundbarkeit braucht ein Flag und eine Restdauer im Spielerblock. Tarnung liegt am Spielerobjekt. Beim Aktivieren setzt der Editor **1.000.000.000 Sekunden** Restdauer. **Verlängern** setzt diese Dauer auch bei einem schon aktiven Effekt. Bereits gespeicherte endliche Effekte bleiben beim unveränderten Speichern erhalten.

Quad-Laser werden im Inventar und in beiden Laser-Waffenbatterien gesetzt. Der Nachbrenner-Kühler ist der Inventargegenstand `Afterburner`, der Konverter `Converter`. Gegenstände lassen sich nur zuweisen, wenn ihre Definition in der Übersetzungstabelle des Spielstands vorhanden ist.

Dies ist ein Dateieditor, kein laufender Trainer. Levelwechsel, Tod, Skripte und Spielregeln können Effekte oder Ausrüstung zurücksetzen. Der Editor verändert die Spiel-EXE nicht.

## Backups und Wiederherstellung

Beende das Spiel. Wähle **Verwalten…** unter **Speicherstände**
oder **Mods verwalten…** im Waffen-Mod-Reiter. Einen Spielstandordner kannst du
auch dann auswählen, wenn nur noch Sicherungen vorhanden sind. Angezeigt
werden `savegNNN`-Slots oder die lose `extra.gam` im Spielordner sowie die
zugehörigen Backups beider Editoren.

Doppelklicke auf einen Spielstand oder ein Backup. Du kannst auch eine Zeile
auswählen und neben **Schließen** auf **Öffnen** klicken. Die Liste schließt
sich erst nach erfolgreichem Laden. Bei Abbruch oder einem Lesefehler bleiben
der Entwurf und die Liste erhalten. Ein geöffnetes Backup lässt den aktiven
Slot unverändert. Mit **Kopie speichern…** sicherst du Änderungen.
**Wiederherstellen** aktiviert das Backup.

Die Ordnerwahl merkt sich den Spielstandordner und den Spielordner getrennt
für dein Windows-Benutzerkonto. Nach einem Neustart kannst du den Vorschlag
bestätigen oder einen anderen Ordner wählen. Bei einem geöffneten Spielstand
zeigt die Verwaltung direkt dessen Ordner an. Oben siehst du beide Ordner.
Halte den Mauszeiger über einen gekürzten Pfad, um ihn vollständig zu lesen.

**Schiffslimits laden…** und **Spielordner öffnen…** merken sich gemeinsam
den zuletzt erfolgreich verwendeten Ordner, auch nach einem Neustart.
Lädst du eine Mission aus `missions`, starten beide Dialoge dort. Spielordner
und Spielstandordner bleiben unverändert. Fehlt der Ordner später, schlagen
beide Dialoge den zuletzt bestätigten Spielordner vor.

**Deaktivieren** oder **Mod-Datei deinstallieren** benennt die Datei in ein
Backup um. Zum Deinstallieren muss im Spielordner eine lesbare `extra.gam`
mit einem unterstützten Schiff liegen. **Mods verwalten…** bleibt auch
ohne gültige Mod verfügbar.
**Wiederherstellen** prüft das gewählte Backup und gibt ihm den
ursprünglichen Namen. Eine vorhandene aktive Datei wird vorher gesichert.
Offene Änderungen am Slot zuerst speichern oder zurücksetzen. Beim Mod-Wechsel
lädt der Editor die Einstellungen neu. Win98 stellt nur unterstützte
Spielstandformate wieder her. Das Fenster bietet keine Löschfunktion.

Vor dem Überschreiben entsteht beispielsweise `saveg000.bak-20261024-210000-0`. Der Editor schreibt und flusht zunächst eine geprüfte neue Datei im Zielordner. Anschließend benennt er das Original als Backup um und setzt die neue Datei an dessen Platz. Scheitert der letzte Schritt, versucht er das Original zurückzusetzen. Scheitert auch das, nennt die Fehlermeldung den Pfad des erhaltenen Original-Backups.

**Dieser Austausch ist auf FAT nicht transaktional.** Bei einem Stromausfall zwischen den Umbenennungen kann der Slotname vorübergehend fehlen. In diesem Fall das erhaltene Backup wieder unter den ursprünglichen Namen wie `saveg000` kopieren. Eine vorhandene Sicherungsdatei wird nicht überschrieben.

## Kompatibilität und Prüfstand

Grundlage ist der gewünschte [Branch `d3-historical`](https://github.com/DescentDevelopers/Descent3/tree/d3-historical), festgehalten auf Commit `84e25b0b411284bad57b34f50fd976f1a8a2367f` vom 16.04.2024.

Unterstützt werden das dortige Little-Endian-Speicherformat 0–2 und der **historische 32-Bit-Spielerblock mit 496 Byte**. Moderne 64-Bit-Spielerblöcke werden absichtlich abgelehnt. Das Speicherlayout wird nicht in andere Spielversionen konvertiert.

Der Editor wurde vom Projektinhaber mit echten Spielständen unter Windows 98 erprobt. Die automatisierten Tests verwenden synthetische Dateien und prüfen den PE-Header sowie die Importe; sie decken nicht jede Mission, jede Modifikation und jeden Spielbuild ab. Details stehen in [`TESTS.md`](TESTS.md).

## Weiterarbeiten und Neubau

Der [ursprüngliche Projektstand](../docs/origin/PROJEKTSTAND-Descent3.md) dokumentiert die früheren Versionen, Quellen, Layouts und Entscheidungen. Die Windows-10/11-Version mit C#-Quelltext liegt im Nachbarordner [`../windows10`](../windows10/LIESMICH.md). Dieses Quelltextpaket enthält keine fertigen EXE-Dateien; die ursprünglichen vollständigen Projektarchive bleiben separat erhalten.

Der vollständige native Quelltext liegt unter `src`, Tests unter `tests`. Zum Neubau werden auf einem **modernen Entwicklungsrechner** der i686-MinGW-w64-C-Compiler und sein Ressourcencompiler `windres` benötigt. Auf dem Windows-98-Zielrechner ist kein Compiler erforderlich.

Beim Build bettet `windres` das Programmsymbol aus `../pics/Startrail-Win98.ico` in `D3EDIT98.EXE` ein. Die Versionsnummer in `src/version.h` gilt für die EXE und die Anzeige neben der Sprachauswahl.

[`d3files.c`](src/d3files.c) liest GAM-Dateien und GAM-Einträge in HOG2-Archiven.
[`d3core.c`](src/d3core.c) liest die Schiffsdefinitionen für die
Schiffslimits und den Waffen-Mod-Export.

```sh
sh build.sh
python3 tests/pe_audit.py D3EDIT98.EXE
```

Auf einem modernen Windows-Rechner mit passendem MinGW-Compiler im PATH kann `build.cmd` verwendet werden. Keine zusätzliche Runtime anbinden und den eigenen CRT-freien Programmeinstieg beibehalten.

Lizenz: **GPL-3.0-or-later**, siehe `LICENSE`. Format und übernommene C++-Deklarationen stammen aus Descent 3, Copyright (C) 2024 Parallax Software. Es werden keine proprietären Spielinhalte mitgeliefert. Dies ist kein offizieller Editor der Descent-Entwickler.
