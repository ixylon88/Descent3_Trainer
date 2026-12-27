# Prüfprotokoll · Windows 10/11

## Feuermuster der Primärwaffen

Beide Editoren prüfen dieselben synthetischen GAM-Dateien aus
`tests/fixtures/make_salvos.py`. Die vier Mikrowellenmuster und eine
Kombination mit Fusion, Vauss, Plasma und Superlaser werden bytegenau
verglichen, erneut geöffnet und zurückgesetzt. Zu den Prüfungen gehören
die Reihenfolge der Ausgänge, Zeitabstände, Tonbelegung, Kosten und die
unveränderte Quad-Maske. Unpassende Geschossnamen, eigene Töne an den
benötigten Stellen und gesperrte Einträge dürfen nicht überschrieben werden.
Die sichtbaren Effekte und die Wiedergabe im Spiel sind manuell zu prüfen.

## Dateiverwaltung und Ordnerwahl

Die Datentests prüfen beide Backupnamen, ungültige Sicherungen,
zwischenzeitlich geänderte Dateien und die bytegenaue Wiederherstellung.
Die WPF-Tests prüfen auch einen Ordner mit nur einem Backup bei leerem
Editor, den Schutz eines offenen Entwurfs, Abbrechen, Mehrfachauswahl
und das Aufräumen bei unveränderten aktiven Slots. Eine fehlende, gesperrte
oder beschädigte `extra.gam` muss die Deinstallation am jeweiligen Ziel sperren.
Geprüft werden auch eine separate Vorlage und der Wechsel zu AppData.

Der Test `OpenSaveOrInspectBackupFromManager` prüft Öffnen und Doppelklick,
leere und mehrfache Auswahl, den Erhalt von Entwürfen bei Abbruch und
Lesefehlern sowie den Schutz geöffneter Backups vor Überschreiben.
Der Layouttest prüft die Gruppenüberschriften und beide Pfadzeilen unter den Spielstanddaten.

Nur auf dem von GitHub bereitgestellten Windows-Runner öffnen die Tests
die Explorer-Dialoge mehrfach mit getrennten Ordnern für Spielstände,
Spiel und Missionen. Der Dateidialog muss `d3.hog` relativ zum gewählten
Spielordner auflösen. Nach geladenen Schiffslimits aus `missions/merc.mn3`
beginnt auch der Spielordnerdialog in `missions`. Abbruch und fehlerhafte
Daten lassen die Vorwahl unverändert. Fehlt der Missionsordner, gilt wieder
der bestätigte Spielordner. Die Werte `Saves`, `Game` und `GameData` stehen unter
`HKCU\Software\ixylon88\D3SaveEditor\Folders`.
Dort wird auch eine synthetische Datei in den Windows-Papierkorb verschoben.
Die übrigen Papierkorbtests verwenden einen temporären Ersatzordner.

## Frühere Testläufe

**Release-Kandidat 1.0.0, 29.11.2026 ([`a473785`](https://github.com/ixylon88/Descent3_Trainer/commit/a473785305877a2da7c94d73285bc8db72e65382)).**
Unter Linux mit Mono bestanden alle 202 Datentest-Assertions. Der Windows-Build und
alle drei MSTest-Tests (Datentest, WPF-Oberfläche und optionale
Launcher-Animation) waren erfolgreich. Die 11 eingecheckten synthetischen
Testdateien stimmen bytegenau mit dem unabhängig erzeugten Satz überein.

**Ergebnis vom 24.10.2026: 123 Datentest-Assertions und 8 Oberflächentest-Assertions bestanden.**

**Inventar und Schiffsfreigaben, 14.11.2026.** 155 Datentest-Assertions und
13 Oberflächentest-Assertions bestanden unter Linux mit Mono 6.12 und Xvfb.
Zusätzliche 32- und 64-Bit-Testdateien prüfen gleichzeitige Änderungen beider
Listen, Auswahlindizes, Mengenlimits, fehlende Aufsammeldefinitionen und
Schiffserlaubnisse bei Lücken in der Schiffstabelle.

Der WPF-Build liefert `D3SaveEditor.exe` und `D3SaveEditor.Core.dll` für AnyCPU. Die Datentests prüfen den Spielstandcode in `D3SaveEditor.Core`.

## Integritätsprüfung vor dem Speichern

Der Test mit `2 0 1 1 1 1` kombiniert Tarnung, Go Wingnut, eine Seeker Mine
und den ersten Guide-Bot-Vorrat (3 auf 42). Der Guide-Bot-Block verschiebt
sich von Byte 13.376 auf 13.644 (32 Bit) bzw. von 13.416 auf 13.684 (64 Bit). Die Offsets zählen ab null.
[`expected_edits.py`](../tests/expected_edits.py) erzeugt die erwarteten Bytes
unabhängig von den Editoren und prüft für beide 32-Bit-Ausgaben denselben SHA-256-Wert.
Einzeltests fügen die beiden Einträge ein und entfernen sie wieder.

Die Gegenproben ändern jeweils ein Byte einer weiterhin lesbaren Ausgabe,
unter anderem im verschobenen Skriptbereich, am Dateiende oder im angeforderten
Vorratswert. Sowohl beim Überschreiben als auch beim Speichern einer Kopie
muss die vorhandene Zieldatei unverändert bleiben.

## Datenformat und Dateischreiben

Der Generator in `tests/make_fixtures.cpp` enthält die vollständigen Spieler-, Effekt- und dynamischen Waffenbatterie-Deklarationen aus dem referenzierten Descent-3-Quelltext. Ein unabhängiger C++-Compiler schreibt daraus die Testdaten. Die Ergebnisse bestätigen insbesondere diese Strukturlängen:

| Struktur | Größe |
|---|---:|
| player, 32-Bit-Pointerlayout | 496 Byte |
| player, 64-Bit-Pointerlayout | 536 Byte |
| effect_info_s | 164 Byte |
| dynamic_wb_info | 108 Byte |
| light_info | 52 Byte |
| custom_anim | 24 Byte |

Geprüft wurden sieben Dateivarianten: 32 und 64 Bit, fehlender Effektblock, gespeichertes Guided-Objekt, komprimiertes Vorschaubild sowie Speicherformat 0 und 1 zusätzlich zu Format 2.

Die Tests prüfen unter anderem:

- Byte-identische Ausgabe beim unveränderten Wiederspeichern, auch nach einer Bearbeitung.
- Beide ABI-Layouts, exakte Energie-/Schildwerte und die Waffenfelder.
- Alle 20 Waffen, Sekundärmunition 65.535 und aktive Waffenauswahl.
- God-Mode und Tarnung inklusive Restdauer; Ein- und Ausschalten beider Effekte.
- Hinzufügen/Entfernen von Kühler, Konverter und Quad-Laser; beide Quad-Waffenbatterien.
- Unveränderte zusätzliche Flags, Flare, andere Spielerfelder und den undurchsichtigen Dateianhang.
- Vollständige Kartensichtbarkeit.
- Ablehnung unbekannter Versionen/Strukturlängen, mehrdeutiger Spielerblöcke, ungültiger Querverweise, abgeschnittener Dateien und inkonsistenter Inventare.
- Ablehnung nicht endlicher Eingabewerte und des Entfernens der letzten vorhandenen Primärwaffe.
- Exakte Backups, erneutes Öffnen geschriebener Dateien, Erkennen inzwischen veränderter Originaldateien und Schutz vorhandener Dateien bei ungültigen Ausgaben.
- Schiffstabellen Version 5 und 6, Längenprüfung und Lesen einer solchen Tabelle aus einem HOG2-Archiv.

## Oberfläche

Die historischen Oberflächenergebnisse vom 24.10. und 14.11.2026 beziehen sich
auf den früheren WinForms-Editor.
Der Windows-Job führt den WPF-Oberflächentest mit synthetischen Dateien und
einen separaten Test für die optionale Launcher-Animation aus.
Der Test öffnet `MainView`, bedient die WPF-Eingabefelder und speichert über
**Speichern + Backup**. Er prüft Spielerwerte, Waffenauswahl, Inventar,
Schiffsfreigaben, Backups und byte-identische Ausgabe bei unveränderten Werten.

`UiBindingChecks` öffnet die verfügbaren Reiter vor und nach dem Laden eines
Spielstands in beiden Sprachen. Fehlerhafte Pfade in den realisierten
WPF-Bindungen führen mit Reiter, Sprache und Bindungspfad zum Testfehler.
`WpfUi.Field` findet Bedienelemente über ihre Namen, auch in verschachtelten
Controls. Die Tests benötigen dafür weder die Reihenfolge der Reiter noch
bestimmte Grid-Zeilen.

`MinimumLayoutInBothLanguages` öffnet die Reiter und den Schiffsdialog auf
Deutsch und Englisch. Bei der Mindestgröße des Hauptfensters prüft der Test
die Spielerbeschriftungen, den Platz für lange Statusmeldungen neben dem
Commit-Link, die Tastaturnavigation und alle sieben Tooltips der Werkzeugleiste.
Lange Ordnerpfade dürfen die Leiste nicht vergrößern und müssen im Tooltip
vollständig lesbar bleiben. Der Test prüft auch den Trenner und die
rechtsbündige Mod-Verwaltung. Bei den Schiffsfreigaben prüft er mit und ohne
Testbild, dass der Abstand vor „Black Pyro“ gleich bleibt und das Bild
rechts neben allen vier Schiffen steht. Ohne ausgewählten Spielordner müssen die
gespeicherten Missionsnamen `d3.mn3`, `merc.mn3` und `AnotherCampaign.mn3`
sichtbar sein. Der Test setzt die
WPF-Skalierung auf 100, 125 und 150 Prozent. Ein Monitorwechsel unter Windows
bleibt ein manueller Test.

`FitStartupToMonitorAndKeepPlayerInputsCompact` prüft die Standardgröße
von 920 × 800 und die Mindesthöhe von 540 logischen Pixeln. Der Test
simuliert einen links angeordneten Full-HD-Monitor mit 150 % Skalierung
und einer 72 Pixel hohen Taskleiste oben. Die verfügbare Höhe beträgt dann
672 logische Pixel. Er prüft außerdem das Maximieren und Wiederherstellen
auf dem Testrechner sowie das horizontale Scrollen bei 800 × 480.
Bei 1920 logischen Pixeln Fensterbreite sollen die Pfade mitwachsen und
die Zahlenfelder unter „Versorgung“ höchstens 140 logische Pixel breit sein.
Die Max-Knöpfe müssen jeweils direkt neben ihrem Eingabefeld bleiben.

Ist `D3_UI_SCREENSHOTS` gesetzt, schreibt der Test PNG-Aufnahmen in diesen
Ordner. Die Aufnahmen verwenden synthetische Testdaten und einen beispielhaften
Spielpfad. Die Prüfung der Mindestgröße überspringt „Datei / Änderungen“.
Für die englischen Galerieaufnahmen ersetzt der Test auch im Dateibericht
den temporären Pfad. Die Dateien mit dem Präfix `gallery-` zeigen außerdem
Go Wingnut mit Sperrhinweis sowie beide Verwaltungsfenster mit ausgewähltem
Backup. Der Windows-Job prüft die 14 Galeriebilder auf dem Runner. Nur der
manuell gestartete Release-Workflow überträgt die Bilder für die gemeinsame
HTML-Galerie.

`LockedSaveRemainsIntactAndCanBeRetried` hält unter Windows einen Spielstand
für Lesezugriffe offen und prüft den gesperrten Dateiaustausch. Der
Speicherversuch lässt die Originalbytes erhalten und räumt die temporäre
Datei auf. Nach dem Entsperren wird erneut gespeichert und das Backup
mit dem Original verglichen.

`DamagedSaveLeavesOpenDraftIntact` öffnet während einer Bearbeitung eine
abgeschnittene Testkopie. Nach Bestätigung und Fehlermeldung sind der
bisherige Reiter, der Entwurf und beide Dateien erhalten. Danach speichert
der Test die Änderung im bisherigen Spielstand und prüft das Backup.

`DecliningCloseKeepsDraftEditable` versucht bei einer ungespeicherten Änderung,
das Fenster zu schließen, und beantwortet die Rückfrage mit **Nein**.
Das Fenster bleibt offen, der Wert kann weiter bearbeitet werden und die
gespeicherte Datei bleibt unverändert.

## Verbleibende Grenzen

Die synthetischen Testdateien werden aus den dokumentierten Strukturen erstellt.
Der Projektinhaber hat den Editor mit echten Spielständen erprobt. Die
automatisierten Tests ersetzen keine Prüfung jeder Mission oder Spielversion.
ABI-Varianten außerhalb der ausdrücklich unterstützten Größen werden abgelehnt.

Die Quelltextreferenz ist Commit `76049bb32d0a391ab35aedcd0716073c1e64d72a` des [Descent-3-Repositories](https://github.com/DescentDevelopers/Descent3).

## Ausführen

Das Testprojekt verwendet MSTest. Der Paket-Restore lädt die Testabhängigkeiten
aus NuGet.

In Visual Studio `windows10/D3SaveEditor.sln` öffnen und im **Test-Explorer**
**Alle ausführen** wählen. Auf der Kommandozeile unter Windows im Repo-Hauptordner:

```powershell
.\test-windows10.cmd
```

Das Projekt `D3SaveEditor.Tests` enthält die synthetischen Spielstände und
die unabhängig berechneten Vergleichsdateien in `tests/fixtures.zip`. Die beiden Spielstandtests entpacken ihre Daten
beim Start in eigene temporäre Ordner. Unter Linux erzeugt `sh test-windows10.sh`
die Testdateien mit einem C++17-Compiler und Python 3 neu und führt die Datentests mit Mono aus.
Die Mono-Entwicklungswerkzeuge `resgen` und `al` bauen die Textressourcen für
beide Sprachen mit.

Wenn sich der Generator ändert, lässt sich das Archiv im Repo-Hauptordner mit
den folgenden Befehlen neu erzeugen.

```sh
sh test-windows10.sh
python3 -m zipfile -c windows10/tests/fixtures.zip windows10/test-output/fixture*
```
