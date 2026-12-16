# Lizenz, Herkunft und Paketänderungen

[English](NOTICE.md)

## Warum die Lizenztexte beiliegen

- Die **GNU GPL v3** liegt als [LICENSE](LICENSE) in beiden ZIPs bei. Beide
  Editoren stehen unter `GPL-3.0-or-later`. Die Speicherformat-Referenz und
  die C++-Testdeklarationen für Win10/11 stammen aus dem
  [GPL-lizenzierten Descent-3-Stand `76049bb3`][d3-gpl].
- Die **historische MIT-Lizenz** gehört zu den C++-Deklarationen für den
  Spielerzustand, die der Win98-Testgenerator aus `d3-historical` (`84e25b0b`)
  übernimmt. Der Text mit Copyright (c) 2024 Kevin Bentley liegt im
  gemeinsamen Quellpaket und in beiden ZIPs. [MIT-Text im Paket][mit-copy] ·
  [Descent-3-Original][d3-mit]
- Die **GCC Runtime Library Exception 3.1** ergänzt die GPL der Hilfsroutine
  `_chkstk_ms` aus `libgcc`, die in die Win98-EXE eingebunden ist. Der Text
  steht im Win98-ZIP in `COPYING.RUNTIME`. [GCC-Quelltext][gcc-runtime]

Die übernommenen Descent-3-Deklarationen tragen in den Editorquellen den
Copyright-Vermerk von Parallax Software (2024). In beiden ZIPs führt
`SOURCE.txt` zum Quelltext des jeweiligen Build-Commits.

[d3-gpl]: https://github.com/DescentDevelopers/Descent3/blob/76049bb32d0a391ab35aedcd0716073c1e64d72a/LICENSE
[d3-mit]: https://github.com/DescentDevelopers/Descent3/blob/84e25b0b411284bad57b34f50fd976f1a8a2367f/LICENSE
[mit-copy]: docs/origin/LICENSE-MIT-from-old-Win98-package.txt
[gcc-runtime]: https://github.com/gcc-mirror/gcc/blob/releases/gcc-13.2.0/libgcc/config/i386/cygwin.S

Der Windows-10/11-Editor nutzt das installierte .NET Framework 4.8. Das ZIP
enthält die eigene EXE, die Kernbibliothek und die Sprachdateien des Editors.

Beide Editoren enthalten das Programmsymbol Startrail. ChatGPT hat das Motiv
für dieses Projekt anhand einer Textbeschreibung erzeugt. Die beiden
ICO-Dateien in `pics/` enthalten dasselbe Motiv in unterschiedlichen Größen
und Farbtiefen.

## Änderungen bei der ursprünglichen Quelltextbereitstellung

Das ursprüngliche Quelltextpaket stammt vom 24.10.2026. Das frühere
Win98-Archiv enthielt denselben historischen MIT-Text. Die Editorquellen
gaben GPL-3.0-or-later an.

- Beide Varianten in `windows98` und `windows10` zusammengeführt.
- Fertige EXE-Dateien und das verschachtelte Vorgänger-ZIP ausgelassen.
- GPL-v3-Lizenztext passend zur vorhandenen Kennzeichnung für Win98 ergänzt.
- Anleitungen an die Quelltextausgabe und ihre neue Ordnerstruktur angepasst;
  die ursprünglichen Anleitungen zur Nachvollziehbarkeit unter `docs/origin` erhalten.
- Gemeinsame README, Herkunftsmanifest, Git-Ignore-Regeln und diese Notiz ergänzt.
- Keine Programmquellen, Tests, Buildskripte oder Laufzeitkonfiguration verändert.

Das Paket enthält keine proprietären Spieldaten. Die ursprünglichen Archive
werden durch diese Ausgabe nicht ersetzt. Zum damaligen Stand waren Tests mit echten Spielständen und
Programmstarts auf Windows-Systemen noch offen. Den aktuellen Teststand
beschreiben die Anleitungen der jeweiligen Variante.

OpenAI-Veröffentlichungshinweise, abgerufen am 24.10.2026:
https://openai.com/policies/eu-terms-of-use/
https://openai.com/brand/

## Dank

Danke an Alan deLespinasse für [GamTool](https://aldel.com/descent/) und
seine Arbeit an der Dokumentation des Descent-3-GAM-Formats. Der
Waffen-Mod-Export stützt sich auf das Format im veröffentlichten
Descent-3-Quellcode.

Diese Hinweise beschreiben die Lizenzgrundlage und die Herkunft dieses Pakets;
sie ersetzen keine individuelle rechtliche Prüfung.
