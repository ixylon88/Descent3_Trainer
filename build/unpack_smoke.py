# SPDX-License-Identifier: GPL-3.0-or-later
"""Read the masked job output as data, without executing it or logging it."""
import base64
import os
from pathlib import Path
import sys

from package_editor import contents, digest

ARCHIVE = 'Descent3_Trainer-Win98.zip'


def unpack(encoded, expected_hash, destination):
    files = contents(base64.b64decode(encoded.strip(), validate=True))
    if set(files) != {ARCHIVE, 'fixture98', 'fixture98-combined'}:
        raise ValueError('Unexpected Win98 smoke test files')
    if digest(files[ARCHIVE]) != expected_hash:
        raise ValueError('The smoke test ZIP differs from the verified Linux build')
    destination.mkdir()
    for name, data in files.items():
        (destination / name).write_bytes(data)


if __name__ == '__main__':
    unpack(Path(sys.argv[1]).read_text(encoding='utf-8-sig'), os.environ['WIN98_SHA256'],
           Path(os.environ['RUNNER_TEMP']) / 'win98-smoke')
