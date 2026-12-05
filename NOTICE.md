# License, provenance, and package changes

[Deutsch](HINWEIS.md)

This notice documents the original source package dated October 24, 2026.

Both editions are marked GPL-3.0-or-later in their source files and original
READMEs. The GPL v3 text is included as `LICENSE` in the repository root and
in both edition directories.

The save format reference and reused C++ declarations are from Descent 3,
Copyright (C) 2024 Parallax Software.

- Modern source revision `76049bb32d0a391ab35aedcd0716073c1e64d72a` in [DescentDevelopers/Descent3](https://github.com/DescentDevelopers/Descent3).
- Historical source revision `84e25b0b411284bad57b34f50fd976f1a8a2367f` on the [`d3-historical` branch](https://github.com/DescentDevelopers/Descent3/tree/d3-historical).

The MIT license text from the earlier Win98 archive bears the notice
Copyright (c) 2024 Kevin Bentley. The repository preserves the file verbatim
at `docs/origin/LICENSE-MIT-from-old-Win98-package.txt`. It documents the
license discrepancy found in that archive. The editor's GPL notices still
apply. Rights to other material depend on the terms that cover it. The
original notices in the source files were retained.

## Changes in the original source distribution

- Combined both editions in `windows98` and `windows10`.
- Omitted the prebuilt EXEs and the nested ZIP of the previous release.
- Added the GPL v3 text for Win98 to match its existing license notices.
- Adapted the manuals to the source distribution and its folder structure.
  Preserved the original manuals in `docs/origin` for reference.
- Added the shared README, provenance manifest, Git ignore rules, and this notice.
- Carried over the program source, tests, build scripts, and runtime configuration as provided.

The source package contains no proprietary game data. The original archives
remain separate. At the time of packaging, tests using real save files and
startup on Windows systems were still pending. The manuals for each edition
describe the current test coverage.

OpenAI references accessed on October 24, 2026. [Europe Terms of Use](https://openai.com/policies/eu-terms-of-use/) · [Brand guidelines](https://openai.com/brand/)

## Acknowledgments

Thanks to Alan deLespinasse for [GamTool](https://aldel.com/descent/) and his
work documenting the Descent 3 GAM table format. The weapon mod exporter
uses the format documented by the released Descent 3 source.

These notices document the licensing and provenance of the package.
Legal review for individual uses is separate.
