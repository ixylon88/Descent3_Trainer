# Descent 3 Savegame Editor

[English](README.md)

Quelltexte zweier grafischer Offline-Editoren für Descent-3-Spielstände.
Mit Hilfe von ChatGPT (OpenAI) entwickelt.

**Version 1.2.1.** Unterstützte Spielstände und Testumfang stehen in den Anleitungen der jeweiligen Variante.

## Neu in 1.2.1

Bei Schild, Energie, Nachbrenner und den Energiekosten der Waffen-Mod akzeptieren
beide Editoren [Punkt und Komma](#dezimalzahlen) als Dezimaltrennzeichen.
Ungültige Eingaben bleiben bis zur Korrektur gelb markiert.
**Deutsch (Schweiz)** verwendet die Schweizer Rechtschreibung und den Dezimalpunkt.

## Änderungen in 1.2.0

- **Spielstände und Mods verwalten.** Öffne per Doppelklick einen Spielstand oder sieh dir ein Backup an. Stelle einen fehlenden Slot wieder her, deaktiviere eine Mod oder hole eine frühere `extra.gam` zurück. Beide Editoren erkennen die Backups der jeweils anderen Variante.
- **Einstellungen pro Schiff.** Wähle Laser-Ersatz, Ton, Feuermuster und Kosten in einem Dialog. Probiere den Mikrowellenrhythmus der Phoenix oder die Dreifach-Fusion des Magnum auf einem anderen kompatiblen Schiff aus.
- **Sekundärsalven.** Wähle Doppelsalven oder beim Magnum-AHT bis zu vier Geschosse auf einmal. Vierersalven für Zielpeilgeschosse, Fragmentgeschosse und Napalmraketen bleiben experimentell.
- **Spielstände prüfen.** Vor dem Schreiben prüfen beide Editoren jede gewünschte Änderung und stellen sicher, dass alle übrigen Bytes unverändert bleiben.
- **Windows 10/11.** Das überarbeitete Fenster passt sich der verfügbaren Bildschirmfläche an. Die Verwaltung kann ausgewählte Dateien in den Papierkorb verschieben. Windows 98 bietet Umbenennen und Wiederherstellen an.

Im [Praxistest mit Descent 3 1.6](https://github.com/ixylon88/Descent3_Trainer/issues/19)
lud das Spiel die Mod aus AppData. [`4f2bb09`](https://github.com/ixylon88/Descent3/commit/4f2bb095270b5b5280371fa6b671be965fe13f62)
baut auf [`4dce5f3`](https://github.com/DescentDevelopers/Descent3/commit/4dce5f3235f6df5b09093333affdb5cbf9316d40) aus `main` auf.
Den Ordner für frühere Builds findest du unter [Waffen-Mod](#waffen-mod).

## Downloads

Die veröffentlichten Programm-ZIPs für Windows 98 und Windows 10/11 stehen
unter [GitHub Releases](https://github.com/ixylon88/Descent3_Trainer/releases) bereit. Das ZIP der
passenden Variante vollständig entpacken. Bei Windows 10/11 den Ordner `de`
mit der deutschen Übersetzung beibehalten.

Für Tests vor dem Merge gibt es [Downloads für Pull Requests](#builds-auf-github).

## Varianten

| Ordner | Zielsystem und Technik | Grundlage des Dateiformats |
| --- | --- | --- |
| [`windows10`](windows10/LIESMICH.md) | Windows 10/11, C#, .NET Framework 4.8, WPF | Descent3 `main`, Revision `76049bb32d0a391ab35aedcd0716073c1e64d72a`; bekannte Spielerlayouts 496/536 Byte |
| [`windows98`](windows98/LIESMICH.md) | Windows 98, natives C/ANSI-Win32, ohne zusätzliche Laufzeitpakete | Descent3 `d3-historical`, Revision `84e25b0b411284bad57b34f50fd976f1a8a2367f`; Spielerlayout 496 Byte |

Die Betriebssystemvariante und das Layout des gespeicherten Spielstands sind
verschiedene Eigenschaften. Die Editoren konvertieren keine Speicherformate.

## Funktionen

- Primär- und Sekundärwaffen sowie Gegenmaßnahmen einzeln hinzufügen/entfernen, aktive Waffen auswählen, Munitionsmenge festlegen.
- Eine `extra.gam` exportieren, mit der der Laser-Slot aller vier Schiffe eines der zehn Standard-Sekundärgeschosse gegen Energie abfeuert.
- Normale Munitionslimits aus eigenen Spieldaten lesen; alternativ 65.535 als technisches Maximum setzen.
- Schild, Energie, Nachbrennerladung, Leben und Punktestand bearbeiten, auch über das Spiellimit hinaus.
- God-Mode, Tarnung, Schnellfeuer, Nachbrenner-Kühler, Energie-Schild-Konverter und Quad-Laser setzen.
- Gegenstände im Spielstand einsehen. Mengen für Force Wall,
  Go Wingnut sowie die fünf Standard-Gegenmaßnahmen bearbeiten, sofern die
  passenden Definitionen im Spielstand vorhanden sind.
- Pyro-GL, Phoenix, Magnum-AHT und den Black Pyro freischalten, sofern sie im
  Spielstand definiert sind. Automatische Wahl des Black Pyro beim Briefing ermöglichen, um ihn z.B. in der Haupkampagne zu nutzen.
- Namen, Funkmeldungen und Vorräte des Guide-Bots bei erkanntem Skriptzustand bearbeiten.
- Gespeicherte Kartensichtbarkeit vollständig aufdecken.
- Geplante Ausgabe prüfen und beim Überschreiben Backups anlegen.
- Deutsch und Englisch über das Sprachmenü umschalten. Unter **Hilfe → Über**
  stehen die mitgelieferten Lizenztexte, Herkunftshinweise und der Repository-Link.

Die genauen Voraussetzungen, Grenzen und Bedienhinweise stehen in den jeweiligen
README-Dateien. Proprietäre Spieldaten und echte Spielstände sind nicht enthalten.

### Dezimalzahlen

Für Energie, Schild, Nachbrenner und die Energiekosten der Waffen-Mod sind
`0,01` und `0.01` gleichermaßen gültig. Zahlen ohne Tausendertrennzeichen
eingeben. Das Sprachmenü bestimmt die Anzeige. **Deutsch** verwendet das
Komma. **Deutsch (Schweiz)** und **English** verwenden den Punkt.

In der Schweizer Variante verwendet der Editor `ss` anstelle von `ß` und
Schweizer Anführungszeichen («…»). Dateipfade und gespeicherte Namen
behalten ihre ursprüngliche Schreibweise.

Der Sprachwechsel passt das Trennzeichen gültiger Eingaben sofort an.
Alle eingegebenen Ziffern bleiben erhalten. Bei einem Fehler wie `0,0.1`
bleibt der Text zur Korrektur stehen. Das Feld wird gelb und ein Hinweis
nennt das betroffene Feld. Nach der Korrektur verschwinden Markierung und
Hinweis. Der Sprachwechsel allein verändert den Spielstand nicht.

### Missionsname und Spielordner

Im Spielstand steht der Dateiname der Mission, etwa `d3.mn3`, `merc.mn3`
oder der Name einer eigenen Mission. Beide Editoren zeigen ihn an, ohne
das Archiv zu öffnen. Descent 3 verwendet das Archivformat HOG2 sowohl für
allgemeine Spieldaten (`.hog`) als auch für Missionspakete (`.mn3`).
Der Spielordner für **Waffen-Mod** enthält `d3.hog`. Die Missionspakete
liegen üblicherweise im Unterordner `missions`. **Schiffslimits laden…**
kann auch ein Missionsarchiv lesen, wenn es Schiffsdefinitionen enthält.

### Waffen-Mod

Eine direkt als Primärwaffe gewählte Sekundärwaffe verwendet ihre übliche
Munition und ihr Schussverhalten. Der Reiter **Waffen-Mod** passt den normalen
Laser über `extra.gam` an, sodass er Sekundärgeschosse mit Schiffsenergie
abfeuert. Der Link unter der Primärwaffenauswahl öffnet den Reiter.

Mit **Spielordner öffnen…** den Ordner mit `d3.hog` wählen. Im
Windows-10/11-Editor die Spielversion angeben. Der Win98-Editor installiert
für das Originalspiel im Spielordner.

Der Editor zeigt das Installationsziel an und lädt automatisch die dort
installierte `extra.gam` oder die Fassung aus den Spielarchiven.
**Mod-Datei öffnen…** öffnet eine andere GAM-Datei oder ein anderes Archiv.
**Auf Standardvorlage zurücksetzen** stellt die automatische Auswahl wieder
her und lädt die Einstellungen der gefundenen Datei.

Die Übersicht zeigt je Schiff den Laser-Ersatz und das gewählte Feuermuster.
Bei mehreren Mustern zeigt sie deren Anzahl. Über **Schiff bearbeiten…** gelangst du zu den Einstellungen
für Laser-Ersatz, Primärwaffen und Sekundärwaffen.

Wähle unter **Laser-Ersatz** ein Geschoss aus, um Quad-Salve und Sekundärton
einzustellen. Neben dem Sekundärton steht der Tonname des gewählten Geschosses.
Mit **Eintrag beibehalten** kannst du allein die Feuermuster ändern. Auch
bei Vorlagen ohne unterstützte Feuermuster lässt sich der Laser ersetzen.
**OK** aktualisiert die Übersicht. **Abbrechen** verwirft alle Änderungen
im Dialog.

Das gewünschte Muster auswählen und die Kosten für dieses Schiff eintragen.
Für **Dreifach-Omega** sind 0,3 Energie voreingestellt. **Dreifach-Napalm** erzeugt drei Strahlen mit
der primären Napalmkanone. Die Vorgabe von 9 Munitionseinheiten entspricht
dem Magnum-AHT, dessen serienmäßiges Muster erhalten bleibt. Die Einstellung
für Napalmraketen ist davon unabhängig.

Bei der **Mikrowellenkanone** beginnt jedes Schiff mit seinem eigenen Muster.
Wähle in der Liste das Vorbild oder **Original**, um den Wechsel rückgängig zu machen.

| Vorbild | Muster der Mikrowellenkanone | Energie je Schritt |
|---|---|---:|
| Pyro-GL | Ein Schuss aus zwei Ausgängen im Wechsel | 0,2 |
| Phoenix | Ein Schuss aus vier Ausgängen reihum | 0,25 |
| Magnum-AHT | Zwei Schüsse gleichzeitig, dann einer | 0,3 |
| Black Pyro | Zwei Schüsse gleichzeitig bei jedem Schritt | 0,2 |

**Dreifach-Fusion** ergänzt den mittleren Ausgang und kostet zunächst
6 Energie. Der Magnum-AHT besitzt dieses Muster bereits. **Doppel-Vauss**
übernimmt das Paar der Phoenix mit 34 Schuss pro Salve. **Plasma** übernimmt
vom Black Pyro den Rhythmus aus sechs Zweierschritten mit längerer Pause
nach dem ersten Paar. Der **Superlaser** kann wie beim Magnum zwischen
zwei Paaren wechseln. Mit Quad feuern alle vier Ausgänge gleichzeitig.
Die neuen Muster sind optional. Abstände und Kosten beziehen sich auf
die eingestellten Feuerschritte. Die Energie für das Aufladen der Fusion
regelt das Spiel zusätzlich.

Beim **Magnum-AHT** lässt sich die Salve für Erschütterungsgeschoß,
Zielpeilgeschoß, Fragmentgeschoß und Napalmrakete einzeln einstellen.
**1 × (Standard)** behält die ursprünglichen Einzelschüsse bei oder stellt
sie wieder her. **2 ×** kostet zunächst zwei Schuss. Bei Erschütterungsgeschossen
wechseln sich dabei zwei Paare von Abschusspunkten ab. **4 ×** nutzt alle
vier Punkte und kostet zunächst vier Schuss.

Nur Erschütterungsgeschosse nutzen ab Werk alle vier Punkte. Für die
anderen drei Geschosse belegt **4 × (experimentell)** zwei zusätzliche
Punkte. Die Abschusspositionen bitte im Spiel prüfen. Fremde
Geschosszuordnungen lässt der Editor unangetastet.

Bei Feuermustern bedeutet 0 kostenlos. Für Munition gelten ganze Zahlen
von 0 bis 65535. Bei einem Verbrauch
von 1 feuert die Vierersalve weiterhin vier Geschosse ab. Der vorhandene
Abschusston erklingt einmal je Salve.
Erst beim Installieren oder Exportieren wird die Mod gespeichert.

Das Fenster zeigt nur passende Feuermuster. Serienmäßige Muster bleiben erhalten.
Beim Black Pyro sind Dreifach-Omega sowie Doppelsalven für Erschütterungs- und
Zielpeilgeschosse bereits eingebaut. Für Fragmentgeschosse und
Napalmraketen lassen sich Doppelsalven zuschalten. Zum Rückgängigmachen
die Mod mit verfügbaren Originalspieldaten öffnen, das Häkchen entfernen
oder **1 × (Standard)** wählen und erneut installieren oder exportieren. Lässt sich das ursprüngliche
Muster nicht sicher bestimmen, bleibt das vorhandene Muster erhalten.

Die Laser-Energie unterhalb der Übersicht muss größer als 0 sein und gilt
für alle Schiffe mit Laser-Ersatz. Enthält die Mod unterschiedliche Energiewerte,
bleiben diese bei leerem Feld erhalten. Der Laser-Slot nutzt die normale Schussmaske des
jeweiligen Schiffs und wechselt beim Quad-Laser-Upgrade auf dessen
Quad-Maske. **Quad-Salve ohne Upgrade** verwendet die Quad-Maske auch beim
normalen Primärfeuer. Bei aktivem Upgrade verdoppelt Descent 3 den
eingestellten Energiepreis.

Bei neuen Mod-Einstellungen ist **Sekundärton** vorausgewählt. Neben dem
Häkchen steht der Name des Abschusstons der gewählten Sekundärwaffe.
Der Abschusston der gewählten Sekundärwaffe erklingt einmal pro normaler oder
Quad-Salve. Bei deaktivierter Option oder fehlendem Abschusston der
Sekundärwaffe gilt der Laser-Ton der Vorlage.
Weicht der gespeicherte Abschusston vom Ton der gewählten Sekundärwaffe ab,
zeigt der Editor die betroffenen Schiffe und bietet den passenden Ton an.
Die Statusleiste meldet die Abweichung und die Auswahl zur Installation.

- **DescentDevelopers-Builds für Windows ab Commit `67244d9`** lesen die lose
  Datei aus `%APPDATA%\Outrage Entertainment\Descent 3`, neben dem Ordner
  `savegame`.
  [Änderung in der Engine](https://github.com/DescentDevelopers/Descent3/pull/628)
- **Das Windows-Original, DescentDevelopers 1.5.0 und frühere Builds**
  verwenden das Arbeitsverzeichnis des Spiels. Im Windows-10/11-Editor ist
  der Spielordner voreingestellt. Das Spiel aus diesem Ordner starten.

Descent 3 beenden und **Mod-Datei installieren** wählen. Beim Aktualisieren
legt der Editor eine datierte Sicherung neben der vorhandenen `extra.gam` an.
Mit **Kopie exportieren…** lässt sich bei Bedarf eine Kopie an einem frei
gewählten Ort speichern. Das Spiel neu starten und im bearbeiteten Schiff
den normalen **Laser** auswählen. Bei aktivem **Superlaser** einmal `1`
drücken. Die Mod gilt für das Schiff in verschiedenen Spielständen und nach
Levelwechseln. Die Lenkrakete
und Black Shark folgen hier dem normalen Primärfeuer. Ihre Lenkung und
manuelle Zündung gehören zur Bedienung im regulären Sekundärwaffen-Slot.

Spiel beenden und **Mod-Datei deinstallieren** wählen. Die installierte
`extra.gam` bleibt als Backup erhalten. Über **Mods verwalten…** lässt sich
eine Sicherung am ausgewählten Installationsort wieder aktivieren. Eine
Mission mit eigener Schiffsdefinition kann den exportierten Eintrag überlagern.

### Spielstände und Mods verwalten

Oben stehen die Pfade zum Spielstandordner und zum Spielordner. Unter
Windows 10/11 nutzen beide Zeilen die Breite unter den Spielstanddaten.
Halte den Mauszeiger über einen gekürzten Pfad, um ihn vollständig zu lesen.
**Verwalten…** unter **Speicherstände** öffnet den Spielstandordner.

Ein Doppelklick oder **Öffnen** lädt den gewählten Spielstand. So kannst du
auch ein Backup ansehen. Der aktive Slot bleibt dabei unverändert.
Änderungen an einem geöffneten Backup kannst du mit **Kopie speichern…** sichern.

Auch ohne aktiven Slot kannst du einen Ordner auswählen und eine Sicherung
wiederherstellen. Dabei bekommt die bisher aktive Datei einen neuen
Backupnamen. Beide Editoren erkennen die Backupnamen der jeweils anderen Version.

Unter Windows 10/11 verschiebt **In den Papierkorb** die Auswahl.
**Backups aufräumen** verschiebt nach Bestätigung alle aufgelisteten Backups
der jeweiligen Ansicht in den Papierkorb, einschließlich deaktivierter Dateien.
Der Windows-98-Editor kann Dateien durch Umbenennen deaktivieren und wiederherstellen.

### Schnellfeuer

**Schnellfeuer** unter **Spieler → Effekte** verwendet den Faktor `0,7` des
[Schnellfeuer-Pickups](https://github.com/DescentDevelopers/Descent3/blob/de4bebf5f2d2523261956d0f28603e426eb88c63/scripts/generic.cpp#L380)
für die Grundwartezeit zwischen Schüssen. Beim Ausschalten gilt wieder der
normale Faktor `1,0`. Ein bereits laufender Power-up-Timer kann den gespeicherten
Effekt beenden.

## Inventar, Gegenmaßnahmen und Schiffsfreigaben

Die Liste **Gespeicherte Einträge** im Reiter **Inventar / Schiffe** zeigt die
Einträge des Spielerinventars. Im Reiter **Gegenmaßnahmen** lassen sich der
Bestand und die aktive Gegenmaßnahme einstellen. Die Menge `0` entfernt einen
bearbeitbaren Eintrag. **Vorhandene: Spiellimit** füllt Chaff, Bouncing Betty,
Seeker Mine und Proximity Mine bis 12 Stück auf. Beim Gunboy sind es 4.
Die Namen der 20 Standardwaffen und fünf Gegenmaßnahmen orientieren sich an
der [Descent-3-Zeichenkettendatei](https://github.com/DescentDevelopers/Descent3/blob/de4bebf5f2d2523261956d0f28603e426eb88c63/scripts/data/fullhog/D3.STR).
Die Originalbeschreibungen, Symbole und Flags vorhandener Einträge bleiben bei
Mengenänderungen erhalten. Neu angelegte Einträge erhalten einen Textnamen und
ein leeres Symbolfeld.

Force Wall und Go Wingnut stammen aus den allgemeinen Spielskripten. Ob sie
als Spieler-Gegenstände verfügbar sind und welche Wirkung sie haben, hängt
von der Spielversion und den Spieldaten ab. Im Spielerinventar werden auch
Missionsgegenstände und vorhandene Guide-Bot-Einträge angezeigt.
Go Wingnut im Inventar und der Vorrat des Guide-Bots sind getrennt gespeichert.
Bei vorhandener Definition ist auch die Menge 0 editierbar. Ein Strich mit
ockerfarbenem Hinweis bedeutet, dass die Definition fehlt oder die Zuordnung
mehrdeutig ist. Gesperrte Einträge bleiben beim Speichern unverändert.

Die Häkchen ergänzen die Schiffserlaubnisse im Spielstand. Die reguläre
Schiffsauswahl im Einzelspieler-Briefing bietet Pyro-GL, Phoenix und Magnum-AHT
an. In Mercenary schaltet ein Skript am Ende von Level 2 den Black Pyro frei
und sperrt den Phoenix.

**Nur Black Pyro erlauben** wählt alle anderen Schiffe ab. Das Spiel übernimmt
den Black Pyro beim nächsten passenden Briefing automatisch, weil er das einzige
erlaubte Schiff ist. In der **Hauptkampagne** wurde das beim Wechsel von Level 1 zu
Level 2 im Spiel ausprobiert und bestätigt. Der Knopf ist auch in Mercenary verfügbar, wenn der
Spielstand eine Schiffsdefinition für den Black Pyro enthält. Das Spiel kann
die Schiffsfreigaben beim Fortschritt auch ins Pilotenprofil übernehmen.

Quelltextstellen für das Format und die Spielregeln

- Spielerdaten und beide Inventare in [`main`](https://github.com/DescentDevelopers/Descent3/blob/de4bebf5f2d2523261956d0f28603e426eb88c63/Descent3/gamesave.cpp#L962-L975) und [`d3-historical`](https://github.com/DescentDevelopers/Descent3/blob/84e25b0b411284bad57b34f50fd976f1a8a2367f/Descent3/gamesave.cpp#L1014-L1030).
- [Aufsammeldefinitionen und Mengenbegrenzungen](https://github.com/DescentDevelopers/Descent3/blob/de4bebf5f2d2523261956d0f28603e426eb88c63/Descent3/multisafe.cpp#L2800-L2981).
- [Zugelassene Schiffsnamen im Briefing](https://github.com/DescentDevelopers/Descent3/blob/de4bebf5f2d2523261956d0f28603e426eb88c63/Descent3/ship.cpp#L124-L129), [automatische Auswahl](https://github.com/DescentDevelopers/Descent3/blob/de4bebf5f2d2523261956d0f28603e426eb88c63/Descent3/TelCom.cpp#L3425-L3456) und [Mercenary-Skript](https://github.com/DescentDevelopers/Descent3/blob/de4bebf5f2d2523261956d0f28603e426eb88c63/scripts/Merc02.cpp#L5095-L5104).

## Guide-Bot

Der Reiter **Guide-Bot** bearbeitet den Namen im gespeicherten Level, die
regelmäßigen Funkmeldungen sowie Feuerlöscher, Go Wingnut, Fernsteuerung,
Begleitschutz und Antivirus. Der Name darf bis zu sieben ANSI-Zeichen und jeder
Vorrat 0 bis 127 Stück umfassen. **Max** setzt den jeweiligen Vorrat auf 127.
**Alle auswählen** setzt leere Vorräte auf 1 und behält vorhandene Mengen bei.
**Alle abwählen** leert alle fünf Vorräte. **Vorhandene: 127** füllt
Vorräte mit positiver Menge auf 127 auf.
Der gespeicherte Schildwert dient zur Anzeige.
Die Felder sind verfügbar, wenn das Objekt und sein OSIRIS-Skriptblock eindeutig
dem Spieler zugeordnet werden können und das gespeicherte Layout bekannt ist.
Fehlt die passende Definition oder ein lesbarer Skriptbereich, ist die
Zuordnung zum Spieler unsicher oder gibt es mehrere Treffer, erklärt der
Reiter die Sperre. Auch ein intakter Spielstand kann davon betroffen sein.
Der Editor lässt die Skriptdaten in diesem Fall unverändert. Die Tests
verwenden synthetische Spielstände für beide ABI-Varianten.

- [Guide-Bot-Skriptzustand](https://github.com/DescentDevelopers/Descent3/blob/de4bebf5f2d2523261956d0f28603e426eb88c63/scripts/AIGame.cpp#L1476-L1536) und [Serialisierung der OSIRIS-Skriptblöcke](https://github.com/DescentDevelopers/Descent3/blob/de4bebf5f2d2523261956d0f28603e426eb88c63/Descent3/OsirisLoadandBind.cpp#L2993-L3015).

## Builds auf GitHub

Bei Pull Requests gegen `dev` oder `master` bietet jeder Workflow nach bestandenen
Prüfungen sein Editor-ZIP an. Bei GitHub anmelden, unter **Actions** den Editor
und den Lauf zum PR auswählen. Das ZIP ist über den Downloadlink in **Summary**
und unter **Artifacts** verfügbar. Einmaliges Entpacken genügt. Der Dateiname
enthält PR-Nummer, getesteten Commit und Laufversuch. Die Zusammenfassung
zeigt auch die SHA-256-Prüfsumme und die Aufbewahrungsfrist in Tagen.

Für diese Downloads gilt die im Repository eingestellte
[Aufbewahrungsfrist](#aufbewahrung-von-ci-daten-und-frühere-releases).
Bildschirmaufnahmen und Testspielstände bleiben auf den Testrechnern.
Bei Pushes auf `dev` und manuellen Testläufen gibt es dieselben Prüfungen ohne Downloads.

| Workflow | Prüfungen |
| --- | --- |
| Windows 98 | Zwei MinGW-w64-Builds unter Ubuntu, Datentests mit ASan/UBSan, Prüfung der PE-Datei und Importe, anschließend Start und Bedienung des geprüften Pakets unter Windows |
| Windows 10 and 11 | Je zwei WPF-Builds unter Linux und Windows, Vergleich aller vier ZIPs, Datentests mit Mono und Oberflächentests unter Windows |

Der Win98-Build übergibt das ZIP und zwei synthetische Spielstände komprimiert
als maskierte Jobausgabe an den Windows-Test. Windows prüft vor dem Entpacken
den SHA-256-Wert. Beide Oberflächentests prüfen die Bilder für die Offline-Galerie
lokal auf den jeweiligen Testrechnern.

### Release-Entwurf vorbereiten

1. In [version.h](windows98/src/version.h) und im [GUI-Projekt](windows10/D3SaveEditor.Gui/D3SaveEditor.Gui.csproj)
   dieselbe neue Version eintragen. Die Änderungen einschließlich der Workflows
   über `dev` nach `master` übernehmen. Den Tag noch nicht anlegen.
2. Unter **Actions → [Release](https://github.com/ixylon88/Descent3_Trainer/actions/workflows/release.yml) → Run workflow**
   den Branch **master** auswählen und den erwarteten Tag als `vX.Y.Z` eintragen.
3. Den Entwurf in der Zusammenfassung des erfolgreichen Laufs öffnen. Die
   Änderungen der Version ergänzen, die Galerie ansehen und den Commit sowie
   alle vier Dateien prüfen. Die Veröffentlichung erfolgt von Hand über
   **Publish release**. Vorher die Einstellung für
   [unveränderliche Releases](https://docs.github.com/en/code-security/concepts/supply-chain-security/immutable-releases)
   im Repository prüfen.

[Release](.github/workflows/release.yml) hält den Commit beim Start fest, ruft
beide Test-Workflows auf und prüft Versionen, eingebettete Commit-IDs und
ZIP-Prüfsummen. Eine Änderung an `master` oder ein vorhandener Tag, Entwurf
oder Release derselben Version stoppt den Vorgang. Nur der Release-Lauf
speichert Dateien vorübergehend für die Übergabe. Er entfernt sie am Ende.
Falls das fehlschlägt, verfallen sie nach einem Tag. Nach einem Fehler einen
eventuell unvollständigen Entwurf prüfen und alle Jobs neu starten. Bestehende
Entwürfe und Dateien bleiben erhalten.

Der Entwurf enthält die unveränderten ZIPs mit Versionsnummer im Dateinamen,
eine eigenständige HTML-Galerie mit 14 Bildpaaren aus synthetischen Testdaten
und `SHA256SUMS.txt` für alle drei Downloads. Nach dem Herunterladen aller
vier Dateien prüft `sha256sum --check SHA256SUMS.txt` im selben Ordner die
Prüfsummen. Im Release-Text stehen der Quellcommit, die Werkzeugversionen
und der Link zur Bauanleitung. Jedes ZIP enthält zusätzlich `SOURCE.txt`,
Prüfsummen aller anderen enthaltenen Dateien und Lizenzhinweise. Beim
Win98-Paket kommen die [deutsche](windows98/LIESMICH.TXT) und die
[englische Kurzanleitung](windows98/QUICKSTART.TXT) hinzu.

### Reproduzierbare Editorpakete

Der Befehl für die jeweilige Ausgabe läuft im Git-Checkout des gewünschten
Commits. Beide Befehle benötigen Git und Python ab 3.10. Sie bauen `HEAD`
zweimal in verschiedenen Verzeichnissen. Lokale Änderungen und optionale
Bilder bleiben außen vor. Mit `--test` laufen im ersten Checkout auch die Tests.

**Windows 10/11** verwendet [SDK 10.0.405](build/global.json) und .NET Framework
4.8. Die feste SDK-Version gilt innerhalb der temporären Checkouts. So kann
die ursprüngliche Solution weiterhin das SDK aus Visual Studio verwenden.
Die drei Dateien `packages.lock.json` legen die Referenzassemblys, MSTest
und alle indirekten Abhängigkeiten fest. Release-Builds prüfen beim Restore
die Paketversionen und Prüfsummen. Das SDK vereinheitlicht die Quellpfade
für die deterministische Kompilierung.

```powershell
python build/reproduce.py win10 --test
```

**Windows 98** verwendet Ubuntu 24.04 x86-64 mit PowerShell 7 (`pwsh`) und den
[festgelegten MinGW-w64-Paketen](build/mingw-packages.txt). Das Skript prüft
die [Hashes von Werkzeugen, Headern und Bibliotheken](build/mingw.sha256).
Der Linker setzt den Zeitstempel auf null. Die PE-Prüfung kontrolliert den
Dateikopf und die Ressourcenverzeichnisse.

```bash
sudo apt-get update
sudo apt-get install -y --no-install-recommends g++ python3 $(cat build/mingw-packages.txt)
python3 build/reproduce.py win98 --test
```

[Der Vergleich](build/reproduce.py) prüft die erzeugten Ressourcen, die Dateiliste,
den SHA-256-Wert jeder Datei und das gesamte ZIP. [Das Packskript](build/package_editor.py)
sortiert die Pfade, verwendet Schrägstriche, setzt alle Zeitstempel auf den
1. Januar 1980 und speichert die Dateien unkomprimiert mit den Rechten `0644`.
Jede Abweichung stoppt den Vorgang vor der Ausgabe. Bei Erfolg liegen ZIP,
`.zip.sha256` und ein separater Prüfbericht unter `out/<Commit>/`.

Unter Linux lässt sich das WPF-Paket mit demselben SDK, PowerShell 7 und
`python3 build/reproduce.py win10` bauen. Mit `--test` werden zusätzlich
Mono und die C++-Werkzeuge aus dem [Workflow](.github/workflows/windows10.yml)
benötigt. Die CI vergleicht alle vier WPF-ZIPs aus Linux und
Windows. Die Oberflächentests laufen unter Windows. Der Paketbuild lässt die
Debugsymbole weg, weil die plattformabhängigen PDB-Prüfsummen auch EXE und
DLL verändern. Normale Builds behalten ihre Debugsymbole. Die mitgelieferte
Konfigurationsdatei verwendet CRLF.

Vergleichbar sind Builds desselben Commits mit den festgelegten Werkzeugen
und Abhängigkeiten. Auch ein Squash-Merge mit unverändertem Quelltext
ändert die eingebettete Commit-ID und damit die Prüfsumme des Pakets.

### Aufbewahrung von CI-Daten und frühere Releases

Für neue Workflow-Läufe, Checks, Commit-Statusmeldungen, Logs und PR-Downloads
gilt die Frist unter [Settings → Actions → General](https://github.com/ixylon88/Descent3_Trainer/settings/actions).
Eine Änderung der
[Aufbewahrungsfrist](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/enabling-features-for-your-repository/managing-github-actions-settings-for-a-repository#configuring-the-retention-period-for-checks-workflow-runs-commit-statuses-artifacts-and-logs-in-your-repository)
lässt bestehende Ablaufdaten unverändert. GitHub entfernt abgelaufene Daten
automatisch. Für den normalen CI-Betrieb ist kein Bereinigungsskript nötig.

Für v1.0.0 bis v1.2.0 verlinken die [Release-Beschreibungen](https://github.com/ixylon88/Descent3_Trainer/releases)
den jeweiligen Build-Commit und nennen den SHA-256-Wert jeder angehängten
Datei. Das Win98-ZIP von [v1.2.0](https://github.com/ixylon88/Descent3_Trainer/releases/tag/v1.2.0)
lässt sich ohne CI prüfen. Dazu im Downloadordner den folgenden Befehl
ausführen und die Ausgabe mit dem Wert für diesen Dateinamen in der
Release-Beschreibung vergleichen.

```powershell
(Get-FileHash -Algorithm SHA256 .\Descent3_Trainer-Win98-v1.2.0.zip).Hash.ToLowerInvariant()
```

Diese Versionen entstanden vor der Einführung reproduzierbarer Builds.
Bei v1.0.0 und v1.1.0 unterscheidet sich der Commit in `SOURCE.txt` vom
getaggten Commit. Beide Commits enthalten für die jeweilige Version
denselben Quellstand.

## Bauen und testen

Die Skripte liegen im Repo-Hauptordner und werden auch von GitHub Actions verwendet.

[`ShipLimits.cs`](windows10/D3SaveEditor.Core/ShipLimits.cs) ist unser Leser
für GAM-Tabellen und HOG2-Archive im Windows-10/11-Editor. Unter Windows 98
liest [`d3core.c`](windows98/src/d3core.c) die GAM-Seiten und
[`d3files.c`](windows98/src/d3files.c) die HOG2-Archive.

| Ziel | Umgebung | Bauen | Testen |
| --- | --- | --- | --- |
| Windows 10/11 | Windows mit .NET SDK und .NET Framework 4.8-Zielpaket | `build-windows10.cmd` | `test-windows10.cmd` |
| Windows 10/11 | Linux mit C++17 und Mono-Entwicklungswerkzeugen | | `sh test-windows10.sh` für die Datentests |
| Windows 98 | Linux mit i686-MinGW-w64, GCC/G++ und Python 3 | `sh build-windows98.sh` | `sh test-windows98.sh` nach dem Build |
| Windows 98 | Windows mit i686-MinGW-w64 | `build-windows98.cmd` | |

In Visual Studio die Solution [`windows10/D3SaveEditor.sln`](windows10/D3SaveEditor.sln)
öffnen. **F5** startet `D3SaveEditor.Gui`. Im **Test-Explorer** führt **Alle ausführen**
die Datentests und den WPF-Oberflächentest aus `D3SaveEditor.Tests` aus.

Die Windows-98-Tests laufen auf dem Linux-Entwicklungsrechner mit ASan/UBSan
und prüfen die Importe der gebauten `windows98/D3EDIT98.EXE`. Auf den
Windows-98-Rechner wird die erzeugte EXE kopiert. Weitere Details stehen in
[`windows10/TESTS.md`](windows10/TESTS.md) und [`windows98/TESTS.md`](windows98/TESTS.md).

[HINWEIS.md](HINWEIS.md) und die Dokumente unter [docs/origin](docs/origin)
dokumentieren die Herkunft des ursprünglich importierten Quelltextpakets.

## Lizenz und Herkunft

**GPL-3.0-or-later**, siehe [`LICENSE`](LICENSE).
Die bereits vorhandenen SPDX-Hinweise und Copyrightangaben bleiben erhalten.
Formatgrundlage und übernommene C++-Deklarationen:
Copyright (C) 2024 Parallax Software, aus
[DescentDevelopers/Descent3](https://github.com/DescentDevelopers/Descent3).

Beide Downloads enthalten neben der GPL des Editors den historischen
MIT-Lizenztext von Descent 3. Im Win98-Paket liegt zusätzlich die
GCC-Laufzeitausnahme in `COPYING.RUNTIME`. Die zugehörigen Quellstände und
Copyrightangaben stehen in [`HINWEIS.md`](HINWEIS.md).

Bei GitHub-Veröffentlichung die Lizenztexte und vorhandenen Copyright- und
Herkunftshinweise beibehalten. Werden auch EXE-Dateien veröffentlicht, den dazu
gehörenden vollständigen Quelltext einschließlich Buildskripten zugänglich machen.
Die Erlaubnis zur Veröffentlichung folgt aus den jeweiligen Lizenzbedingungen;
die OpenAI-Ausgaberechte heben Rechte Dritter nicht auf.

## Mitwirkung

Projektidee und Anforderungen: ixylon88. Die Editor-Implementierungen und ihre
Dokumentation wurden im Dialog mit ChatGPT/Codex (OpenAI) erstellt. Die Kennzeichnung
beschreibt die Mitwirkung des KI-Werkzeugs; sie ist keine Behauptung eigener
Urheberrechte von ChatGPT/Codex oder einer Prüfung/Freigabe durch OpenAI.
Die Beiträge aus Descent 3 werden durch die vorhandenen Herkunftshinweise gewürdigt.

Eigenständiges Community-Projekt. Keine offizielle Veröffentlichung der
Descent-Entwickler oder von OpenAI.

Der ursprüngliche technische Fortsetzungsstand ist unter
[`docs/origin/PROJEKTSTAND-Descent3.md`](docs/origin/PROJEKTSTAND-Descent3.md) erhalten.
