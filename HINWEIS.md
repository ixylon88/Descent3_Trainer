# Lizenz, Herkunft und Paketänderungen

[English](NOTICE.md)

Beide Editorvarianten stehen unter **GPL-3.0-or-later**. Der vollständige
Text der GNU GPL v3 liegt als [LICENSE](LICENSE) im Repository und in
beiden Downloadpaketen bei. Die Pakete enthalten diese Hinweise und
in `SOURCE.txt` den Quelltextlink zum exakten Build-Commit.

Das Speicherformat und die übernommenen C++-Deklarationen stammen aus
Descent 3, Copyright (C) 2024 Parallax Software.

- Die moderne Revision `76049bb3` von DescentDevelopers/Descent3 liefert
  die Formatgrundlage unter [GPL v3](https://github.com/DescentDevelopers/Descent3/blob/76049bb32d0a391ab35aedcd0716073c1e64d72a/LICENSE).
- Die historische Revision `84e25b0b` auf `d3-historical` enthält den
  [MIT-Lizenztext](https://github.com/DescentDevelopers/Descent3/blob/84e25b0b411284bad57b34f50fd976f1a8a2367f/LICENSE)
  mit Copyright (c) 2024 Kevin Bentley. Beide Pakete enthalten den
  [historischen Lizenztext im Wortlaut](docs/origin/LICENSE-MIT-from-old-Win98-package.txt).
  Die Copyrightangaben zu den Descent-3-Deklarationen stehen auch in den
  Editorquellen.

Der native Win98-Build bindet Compiler-Hilfsroutinen aus GCCs `libgcc` ein.
Das Win98-Paket enthält zusätzlich zum GPL-Text die **GCC Runtime Library
Exception, Version 3.1**, in `COPYING.RUNTIME`. Der
[GCC-Quellcode mit Lizenzhinweis](https://github.com/gcc-mirror/gcc/blob/releases/gcc-13.2.0/libgcc/config/i386/cygwin.S)
nennt die Lizenzbedingungen der Windows-x86-Hilfsroutinen.

Der Windows-10/11-Editor nutzt das installierte .NET Framework 4.8. Das ZIP
enthält die eigene EXE, die Kernbibliothek und die Sprachdateien des Editors.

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
