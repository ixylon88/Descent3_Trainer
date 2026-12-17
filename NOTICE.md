# License, provenance, and package changes

[Deutsch](HINWEIS.md)

## Why these license texts are included

- The **GNU GPL v3** is the license text for both editions. Both are licensed
  under `GPL-3.0-or-later` and include [LICENSE](LICENSE) in the ZIP. The
  Win10/11 save format reference and C++ test declarations come from Descent 3
  revision `76049bb3`, which is also [licensed under GPL v3][d3-gpl].
- The **historical MIT license** covers the C++ player state declarations
  copied from `d3-historical` (`84e25b0b`) into the Win98 test generator.
  The text with Copyright (c) 2024 Kevin Bentley is included in the shared
  source package and in both ZIPs. [Bundled MIT text][mit-copy] ·
  [Original Descent 3 license][d3-mit]
- The **GCC Runtime Library Exception 3.1** supplements the GPL for the
  `_chkstk_ms` support routine from `libgcc` linked into the Win98 EXE.
  The Win98 ZIP includes the exception as `COPYING.RUNTIME`. [GCC source][gcc-runtime]

The editor sources retain the 2024 Parallax Software copyright notice for
the Descent 3 declarations. The `SOURCE.txt` file in each ZIP points to
the source for that build's exact commit.

[d3-gpl]: https://github.com/DescentDevelopers/Descent3/blob/76049bb32d0a391ab35aedcd0716073c1e64d72a/LICENSE
[d3-mit]: https://github.com/DescentDevelopers/Descent3/blob/84e25b0b411284bad57b34f50fd976f1a8a2367f/LICENSE
[mit-copy]: docs/origin/LICENSE-MIT-from-old-Win98-package.txt
[gcc-runtime]: https://github.com/gcc-mirror/gcc/blob/releases/gcc-13.2.0/libgcc/config/i386/cygwin.S

The Windows 10/11 editor uses the installed .NET Framework 4.8. The ZIP
contains the editor's own executable, core library and language resources.

Both editors embed the Startrail icon. ChatGPT generated the artwork for
this project from a text description. The two ICO files in `pics/` use the
same artwork with different sizes and color depths.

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
