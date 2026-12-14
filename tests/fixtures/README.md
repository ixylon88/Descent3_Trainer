# Weapon Mod fixture

[`weapon-mod-1.1.gam`](weapon-mod-1.1.gam) was written by the v1.1.0 exporter
using four synthetic version 6 ship pages from `ModShipPage` in
[`TestRunner.cs`](../../windows10/tests/TestRunner.cs). The synthetic pages use
the `Fixture-` name prefix, a firing mask of 3 and a Quad mask of 15.

Each ship fires Smart Missiles from its Laser slot at one energy per salvo
and starts with the template's Laser sound. Both editors use this file to test
whether they offer the secondary firing sound for all four ships.
