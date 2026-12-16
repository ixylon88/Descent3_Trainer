# SPDX-License-Identifier: GPL-3.0-or-later
"""Reference byte strings for the 2 0 1 1 1 1 fixtures, independent of both editors."""
from hashlib import sha256
from pathlib import Path
from struct import pack, pack_into
import sys


def expected(path):
    original = path.read_bytes()
    delta = len(original) - 14670
    assert delta in (0, 40)
    assert original[11424] == 0 and original[12301 + 64:12301 + 73] == b'Testpilot'
    assert original[13376 + delta + 8] == 3
    # Player counts differ by ABI. The inventory streams follow the guided handle.
    cargo, mines = (312, 324) if delta == 0 else (320, 344)
    wingnut = (pack('<6i', 7, 7, 5, 5, 0, 1) + b'Go Wingnut\0\0GoWingNut\0' + pack('<i', 0x83))
    seeker = (pack('<6i', 5, 7, 5, 8, 0, 1) + b'Seeker Mine\0\0SeekerMine\0' + pack('<i', 0x87))
    cloak = bytearray(167)
    pack_into('<BHi', cloak, 0, 1, 164, 1)
    pack_into('<f', cloak, 7, 1)
    pack_into('<f', cloak, 15, 1e9)
    pack_into('<i', cloak, 59, -1)
    pack_into('<fii', cloak, 143, 1, -1, -1)
    for case in ('cargo', 'mine', 'all'):
        # Work backwards at known input offsets. Everything else, including
        # both selection words and the complete OSIRIS suffix, stays verbatim.
        data = bytearray(original)
        if case == 'all':
            data[13376 + delta + 8] = 42
        if case != 'cargo':
            pack_into('<i', data, 12301 + mines, 4)
            pack_into('<i', data, 13012 + delta, 4)
            data[13221 + delta:13221 + delta] = seeker
        if case != 'mine':
            pack_into('<i', data, 12301 + cargo, 4)
            pack_into('<i', data, 12801 + delta, 4)
            data[13008 + delta:13008 + delta] = wingnut
        if case == 'all':
            data[11424:11425] = cloak
            if not delta:
                # Same complete output required of both 32-bit editors.
                assert sha256(data).hexdigest() == '8c2dbe95682e669109914e22a724e6d45d1843108fe628122aded0331365a5d6'
        path.with_name(path.name + '-' + case).write_bytes(data)


for filename in sys.argv[1:]:
    expected(Path(filename))
