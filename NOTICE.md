# License, provenance, and package changes

[Deutsch](HINWEIS.md)

Both editions of the editor are licensed under **GPL-3.0-or-later**.
The full GNU GPL v3 text is included as [LICENSE](LICENSE) in the repository
and in both binary downloads. The downloads also include these notices and
`SOURCE.txt` with the source archive for the exact build commit.

The save format reference and reused C++ declarations are from Descent 3,
Copyright (C) 2024 Parallax Software.

- Modern revision `76049bb3` of DescentDevelopers/Descent3 provides the save
  format reference under [GPL v3](https://github.com/DescentDevelopers/Descent3/blob/76049bb32d0a391ab35aedcd0716073c1e64d72a/LICENSE).
- Historical revision `84e25b0b` on `d3-historical` includes the
  [MIT license](https://github.com/DescentDevelopers/Descent3/blob/84e25b0b411284bad57b34f50fd976f1a8a2367f/LICENSE)
  with Copyright (c) 2024 Kevin Bentley. Both downloads include the
  [verbatim historical license text](docs/origin/LICENSE-MIT-from-old-Win98-package.txt).
  The original copyright notices for the Descent 3 declarations are also
  recorded in the editor sources.

The native Windows 98 build links compiler support routines from GCC's
`libgcc`. The Win98 download includes the **GCC Runtime Library Exception
version 3.1** as `COPYING.RUNTIME`, alongside the GPL v3 text. The
[GCC source and license notice](https://github.com/gcc-mirror/gcc/blob/releases/gcc-13.2.0/libgcc/config/i386/cygwin.S)
describe the licensing of the Windows x86 support routines.

The Windows 10/11 editor uses the installed .NET Framework 4.8. The ZIP
contains the editor's own executable, core library and language resources.

## Changes in the original source distribution

The original source package dates from October 24, 2026. Its earlier
Win98 archive contained the same historical MIT text while the editor
sources specified GPL-3.0-or-later.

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
