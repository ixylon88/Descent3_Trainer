# Prüfprotokoll · Windows 98

## Galerieaufnahmen

Der Windows-Test nimmt die Fenster des gepackten Editors
mit `PrintWindow` auf. Die Aufnahmen entstehen auf dem Windows-Runner von
GitHub mit synthetischen Spielständen und einer Test-Mod. Sie zeigen unter
anderem Go Wingnut mit und ohne Sperre, die Einstellungen von Magnum und Pyro-GL und
beide Verwaltungsfenster mit ausgewähltem Backup. Der Test prüft die
14 Galeriebilder auf dem Runner. Nur der manuell gestartete Release-Workflow
überträgt die Bilder für die gemeinsame HTML-Galerie.

## Feuermuster der Primärwaffen

Beide Editoren prüfen dieselben synthetischen GAM-Dateien aus
`tests/fixtures/make_salvos.py`. Die vier Mikrowellenmuster und eine
Kombination mit Fusion, Vauss, Plasma und Superlaser werden bytegenau
verglichen, erneut geöffnet und zurückgesetzt. Zu den Prüfungen gehören
die Reihenfolge der Ausgänge, Zeitabstände, Tonbelegung, Kosten und die
unveränderte Quad-Maske. Unpassende Geschossnamen, eigene Töne an den
benötigten Stellen und gesperrte Einträge dürfen nicht überschrieben werden.
Die sichtbaren Effekte und die Wiedergabe im Spiel sind manuell zu prüfen.

**Release-Kandidat 1.0.0, 29.11.2026 ([`a473785`](https://github.com/ixylon88/Descent3_Trainer/commit/a473785305877a2da7c94d73285bc8db72e65382)).**
Mit ASan/UBSan bestanden alle 362 nativen Datentest-Assertions. Der Build und
die PE-Prüfung aller 57 Importe waren erfolgreich. Zusätzlich zu den ursprünglichen
System-DLLs wird `SHELL32` für die About-Links verwendet. Die Prüfung ersetzt
keinen Laufzeittest auf Windows 98.

**Inventar und Schiffsfreigaben, 14.11.2026.** 315 Assertions bestanden unter
Linux mit AddressSanitizer und UndefinedBehaviorSanitizer. Die zusätzliche
Testdatei prüft Änderungen beider Listen, Auswahlindizes, Mengenlimits,
fehlende Aufsammeldefinitionen und Schiffserlaubnisse bei Lücken in der
Schiffstabelle. GCC/MinGW-w64 14.2 hat den Win98-Build erstellt. Die PE-Prüfung
bestätigte alle 49 Importe im damaligen Stand.

**Leere Bestände.** Die Tests speichern und öffnen einen Spielstand mit
abgewählten Sekundärwaffen und Gegenmaßnahmen erneut. Eine zusätzliche
Gegenmaßnahme bleibt beim Leeren der Standardbestände erhalten.

## Integritätsprüfung vor dem Speichern

Der Test mit `2 0 1 1 1 1` kombiniert Tarnung, Go Wingnut, eine Seeker Mine
und den ersten Guide-Bot-Vorrat (3 auf 42). Der Guide-Bot-Block verschiebt
sich von Byte 13.376 auf 13.644. Die Offsets zählen ab null.
[`expected_edits.py`](../tests/expected_edits.py) erzeugt die erwarteten Bytes
unabhängig von den Editoren und prüft für beide 32-Bit-Ausgaben denselben SHA-256-Wert.
Einzeltests fügen die beiden Einträge ein und entfernen sie wieder.

Die Gegenproben ändern jeweils ein Byte einer weiterhin lesbaren Ausgabe,
unter anderem im verschobenen Skriptbereich, am Dateiende oder im angeforderten
Vorratswert. Sowohl beim Überschreiben als auch beim Speichern einer Kopie
muss die vorhandene Zieldatei unverändert bleiben.

## Ursprünglicher Prüfstand vom 24.10.2026

**299 Assertions** in den nativen C-Daten-/Dateitests, ausgeführt auf dem Linux-Testhost mit AddressSanitizer und UndefinedBehaviorSanitizer. LeakSanitizer wurde deaktiviert, weil ihm in dieser isolierten Umgebung der erforderliche Zugriff auf `/proc` fehlt; es wird deshalb kein bestandener Lecktest behauptet.

Ein unabhängiger C++17-Generator enthält die originalen Deklarationen des historischen Branches und bestätigt per `static_assert` die Größen und Offsets. 32-Bit-Pointer werden auf dem 64-Bit-Testhost explizit als 32-Bit-Felder abgebildet. Bestätigt wurden `player=496`, `effect_info_s=164`, `dynamic_wb_info=108`, `light_info=52` und `custom_anim=24` Byte.

Sechs synthetische Varianten wurden geprüft: Format 2 normal, fehlender Effektblock, Guided-Objekt, komprimiertes Vorschaubild sowie Format 1 und 0.

Die Assertions umfassen:

- Unveränderte Dateien bleiben byte-identisch, auch nach erneutem Öffnen bearbeiteter Ausgaben.
- Alle zwanzig Waffen samt aktiver Auswahl, Stückzahlen, Spielerwerten, Kartenbytes und Ausrüstung.
- Unverwundbarkeit und Tarnung inklusive langer Restdauer; endliche ursprüngliche Power-up-Zeiten bleiben unverändert, wenn sie nicht bearbeitet werden.
- Inventar-Einträge und Quad-Flags beider Laserbatterien werden gemeinsam geändert.
- Zusatzbits, Flare, weitere Spielerfelder und der undurchsichtige Dateianhang bleiben erhalten.
- Unbekannte Versionen und moderne 64-Bit-Strukturen, fehlerhafte Querverweise, inkonsistente Inventare, abgeschnittene Dateien, ungültige Zahlen und das Entfernen der letzten Primärwaffe werden abgelehnt.
- SHA-256 wird gegen die bekannten Vektoren für leer, `abc` und eine Million `a` geprüft.
- Kopien verändern das Original nicht; Backups enthalten die ursprünglichen Bytes; inzwischen veränderte Originale werden erkannt.
- Per Fehler-Injektion ausgelöste Austauschfehler führen zur Wiederherstellung. Wenn auch das Zurücksetzen fehlschlägt, bleibt der Originalinhalt im gemeldeten Backup erhalten.
- Schiffstabellen, HOG2-Archivoffsets und ihre Längenprüfungen.

Für dieselbe historische Eingabedatei und dieselben Optionen wurde zusätzlich die Ausgabe des vorherigen, separat in C# implementierten Editors erzeugt. **Die Ausgaben sind Byte für Byte identisch.**

## Prüfung der EXE

`tests/pe_audit.py` prüft die echte erzeugte EXE ohne Zusatzpakete:

- PE32 / x86, GUI-Subsystem.
- Betriebssystemversion 4.0 und Subsystemversion 4.0.
- Kein CLR-, TLS- oder moderner Load-Configuration-Initialisierungsblock.
- Keine CRT-, .NET-, MFC-, UCRT- oder KernelEx-Abhängigkeit.
- Ausschließlich `KERNEL32`, `USER32`, `GDI32`, `COMDLG32`, `COMCTL32`, `SHELL32`, `OLE32` und `ADVAPI32`.
- Alle importierten Funktionen stehen auf der expliziten Liste klassischer APIs. Die EXE verwendet keine ordinalen Importe.

Beim ursprünglichen Prüfstand war der Compiler GCC/MinGW-w64 13.2.0; das Ziel ist weiterhin i386 mit x87, ohne SSE. Die EXE verwendet einen eigenen `WinMainCRTStartup`-Einstieg. Die Versionsangaben allein wären kein ausreichender Kompatibilitätsnachweis; deshalb werden auch Abhängigkeiten und Initialisierungsverzeichnisse geprüft.

## Praxistest

Der Linux-Build übergibt das geprüfte ZIP und zwei synthetische Spielstände
als maskierte Jobausgabe direkt an **Start the packaged Win98 editor**.
Der Windows-Job prüft den SHA-256-Wert des ZIPs vor dem Entpacken und startet
die EXE mit und ohne synthetischen Spielstand. Er prüft die Standardreiter,
die Reiterauswahl, die Sichtbarkeit des Spielerfelds, den Speicherknopf und
das normale Schließen. Die Bedienelemente werden über ihre Win32-IDs gefunden.

Der Test wählt getrennte Ordner für die Installation und für Sicherungen.
Er bricht einen Ordnerwechsel ab, startet den Editor erneut und bestätigt
die Vorwahl im klassischen Ordnerbaum. Aus dem einzigen vorhandenen Backup
muss wieder ein bytegleicher Spielstand werden. Ein geladener Slot hat
Vorrang vor dem gemerkten Ordner. Der Test prüft auch das Deaktivieren und
Wiederherstellen der installierten Mod bei unverändertem Spielarchiv.
Der Test öffnet ein einzelnes Backup ohne Wiederherstellung. Er wechselt
über die Doppelklickmeldung und über den Öffnen-Knopf zwischen zwei Slots.
Abbruch und eine beschädigte Datei müssen Liste und Entwurf erhalten.
Er kontrolliert die Registrierung der Tooltips und die getrennte Anzeige
von Dateiname, Spielstandordner und Spielordner. Die Spielstände verweisen
auf `fixture.mn3` und `merc.mn3`. Beide Namen müssen ohne installiertes
Missionspaket sichtbar sein. Nach einem externen
Austausch gegen eine defekte `extra.gam` müssen sowohl der Waffen-Mod-Reiter
als auch die Verwaltung die Deinstallation sperren.

Der Dateidialog muss `missions\merc.mn3` relativ zum gemerkten Spielordner
auflösen. Die Ordnerwahl für das Spiel startet danach in `missions`, auch nach
Abbruch und Neustart. Das Mod-Ziel und der Spielstandordner bleiben unverändert.

Die Vorwahl nutzt die Werte *Game*, *GameData* und *Saves* unter
`HKCU\Software\ixylon88\D3Edit98\Folders`. Der Test setzt seine
Einträge nach dem Durchlauf auf den vorherigen Stand zurück.

Bei einer ungespeicherten Änderung beantwortet der Test die Rückfrage
beim Schließen mit **Nein**. Er prüft, dass das Fenster offen bleibt,
der Entwurf weiter bearbeitet werden kann und die gespeicherte Datei
unverändert bleibt.

Der Test öffnet über den Dateidialog auch eine abgeschnittene Testkopie
bei laufender Bearbeitung. Nach der Fehlermeldung prüft er Reiter, Entwurf
und Dateiinhalte. Danach speichert er den Entwurf, vergleicht das Backup
mit der ursprünglichen Datei und öffnet den gespeicherten Stand erneut.

Mit der entpackten EXE und dem von `test-windows98.sh` erzeugten
`windows98/test-output/fixture98` lässt sich der Test unter Windows aufrufen.

```powershell
.\windows98\tests\smoke-ui.ps1 -Editor .\D3EDIT98.EXE -Fixture .\windows98\test-output\fixture98
```

Der Projektinhaber hat den Editor unter Windows 98 mit echten Spielständen
erprobt. Für die Darstellung und die Kompatibilität auf Windows 98 ist
der Sichttest in einer Win98-VM weiterhin relevant.

Die erzeugten Testdateien sind keine spielbaren Speicherstände. Sie werden nicht als solche angeboten.

## Reproduzieren

Im Repo-Hauptordner auf einem Linux-Rechner mit i686-MinGW-w64, C/C++-Compiler und Python:

```sh
sh build-windows98.sh
sh test-windows98.sh
```

Das ergibt 362 Assertions. Der enthaltene `tests/Golden.cs` erzeugt den
ursprünglichen Vergleichsfall mit dem C#-Editor. Wird dessen Ausgabepfad dem
C-Testprogramm als zweites Argument übergeben, kommt die Byteprüfung der beiden
Ausgaben hinzu. Die Fortsetzungsnotiz beschreibt die Vergleichsoptionen.
