# Weapon Mod fixture

[`weapon-mod-1.1.gam`](weapon-mod-1.1.gam) was written by the v1.1.0 exporter
using four synthetic version 6 ship pages from `ModShipPage` in
[`TestRunner.cs`](../../windows10/tests/TestRunner.cs). The synthetic pages use
the `Fixture-` name prefix, a firing mask of 3 and a Quad mask of 15.

Each ship fires Smart Missiles from its Laser slot at one energy per salvo
and starts with the template's Laser sound. Both editors use this file to test
whether they offer the secondary firing sound for all four ships.

## Firing patterns

[`make_salvos.py`](make_salvos.py) creates synthetic version 5 and 6 ship pages
with different firing points, delays, sounds and inactive bytes. Both editors
compare whole exports against the same references for Omega, primary Napalm spray, pairs, Magnum
Concussion, all options together and a simultaneous Laser replacement with
Quad and secondary sound. The cost fixtures vary energy and ammo per ship, including zero. The adjusted
fixture changes only two cost fields, so the full comparison also protects
all launch sounds. Additional cases cover incompatible and custom data.

Run `python3 tests/fixtures/make_salvos.py` to refresh [`salvos.zip`](salvos.zip)
for the Windows tests. The Linux suites regenerate these files directly.
