# Prüfprotokoll · Windows 10/11

**Release-Kandidat 1.0.0, 29.11.2026 (`a473785`).** Die
[GitHub-Pipeline](https://github.com/ixylon88/Descent3_Trainer/actions/runs/46296358441)
bestand 202 Datentest-Assertions unter Linux mit Mono. Der Windows-Build und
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

Das Projekt `D3SaveEditor.Tests` enthält die elf von `make_fixtures.cpp` erzeugten
synthetischen Testdateien in `tests/fixtures.zip`. Die beiden Spielstandtests entpacken ihre Daten
beim Start in eigene temporäre Ordner. Unter Linux erzeugt `sh test-windows10.sh`
die Testdateien mit einem C++17-Compiler neu und führt die Datentests mit Mono aus.
Die Mono-Entwicklungswerkzeuge `resgen` und `al` bauen die Textressourcen für
beide Sprachen mit.

Wenn sich der Generator ändert, lässt sich das Archiv im Repo-Hauptordner mit
den folgenden Befehlen neu erzeugen.

```sh
sh test-windows10.sh
python3 -m zipfile -c windows10/tests/fixtures.zip windows10/test-output/fixture*
```
