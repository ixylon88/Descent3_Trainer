# SPDX-License-Identifier: GPL-3.0-or-later
"""Synthetic GAM pages and complete reference exports for both editors."""
from pathlib import Path
from struct import pack
import sys
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo

SHIPS = ['Pyro-GL', 'Phoenix', 'Magnum-AHT', 'Black Pyro']
NAMES = {0: 'Laser', 7: 'Napalm', 9: 'Omega', 10: 'Concussion', 11: 'homing', 15: 'Frag', 17: 'NapalmRocket'}


def string(value):
    return value.encode('ascii') + b'\0'


def primary_cycle(ship, slot, case):
    """Independent expected bytes, including inactive fields that must survive a switch."""
    masks = ([8, 16], [4, 8, 16, 2], [5, 2], [24, 24])
    costs = (.2, .25, .3, .2)
    delays = (.1, .16, .1, .095)
    all_modes = case == 'primary-all'
    default = {
        1: ([[4, 2], [6], [24], [4, 2]][ship], [0.1, .22, .2, .1][ship], [17, 34, 34, 17][ship]),
        2: (masks[ship], delays[ship], costs[ship]),
        3: ([6] * (6 if ship == 3 else 1), [.31, .0725] if ship == 3 else [.15, .16, .15][ship], .1),
        4: ([[6], [24], [7], [6]][ship], [.66, .792, 1.122, .66][ship], [3, 2, 6, 3][ship]),
        5: ([12, 18] if ship == 2 else [6], [.25, .26, .24, .27][ship], [.25, .25, .3, .25][ship]),
    }
    original, delay, cost = default[slot]
    pattern = original
    if slot == 2 and (all_modes or case[-1].isdigit()):
        donor = (ship + 1) % 4 if all_modes else int(case[-1])
        pattern, delay, cost = masks[donor], delays[donor], costs[donor]
    if all_modes:
        if slot == 1 and ship in (0, 3):
            pattern, delay, cost = [6], .22, 34
        elif slot == 3 and ship != 3:
            pattern, delay = [6] * 6, [.31, .0725]
        elif slot == 4 and ship != 2:
            pattern, cost = [25 if ship == 1 else 7], 6
        elif slot == 5 and ship != 2:
            pattern, delay, cost = [12, 18], .24, .3

    waits = [.25 * (i + 1) for i in range(8)]
    for steps, seconds in ((original, default[slot][1]), (pattern, delay)):
        times = seconds if isinstance(seconds, list) else [seconds, seconds]
        waits[:len(steps)] = [times[0]] + [times[1]] * (len(steps) - 1)
    stored = pattern + original[len(pattern):]
    sounds = [f'Primary-{slot}' if i < len(stored) else 'Default' for i in range(8)]
    name = ['Laser', 'Vauss', 'Raygun', 'Plasma', 'Fusion', 'Laser Level 5 -Yellow'][slot]
    names = [name] * 5 + ['Unused'] * 3
    flags = 64 if slot == 1 else 0
    if case == 'primary-custom':
        if slot == 2 and ship == 0:
            names[1] = 'Other'
        if slot == 2 and ship == 3:
            sounds[2] = 'Custom'
        if slot == 4:
            flags = 16
    return pattern, stored, waits, sounds, names, flags, cost


def ship_page(ship, case):
    version = 5 if ship == 1 else 6
    data = pack('<H', version) + string(SHIPS[ship]) + bytes(6) + bytes(range(88))
    pair = [8, 16] if ship == 1 else [2, 4]
    laser = case in ('laser', 'laser-costs') or (case == 'laser-fours' and ship == 2)
    custom_costs = case in ('costs', 'laser-costs', 'adjusted')
    if custom_costs:
        # Distinct costs across ships and slots, including a free salvo.
        omega = [.125 if case != 'adjusted' else .00125, 0, .3, .3]
        rounds = {(0, 7): 3, (1, 7): 0, (3, 7): 6, (0, 11): 1, (0, 15): 0, (2, 11): 3, (2, 10): 1 if case != 'adjusted' else 3, (3, 15): 5}
    for slot in range(21):
        data += bytes([int(case.startswith("primary-") and slot == 4)]) + bytes(3) + pack('<I', slot * 9)
        energy, ammo, flags = 0, 1, 0
        masks = [1]
        points = [0]
        if slot == 0:
            energy, ammo = (23 if laser else 1), 0
            masks = [15, 15] if laser else [3, 3]
            points = range(8)
        elif slot == 7:
            triple = custom_costs or ship == 2 or case in ('napalm', 'all', 'laser')
            ammo, flags = (9 if triple else 7), 0x41
            masks = [0x19 if ship == 2 else 7 if triple else 1 if ship == 1 else 6]
            points = range(6 if ship == 2 else 3)
        elif slot == 9:
            triple = custom_costs or ship == 3 or case in ('omega', 'all', 'laser')
            energy, ammo, flags = (.3 if triple else .25 if ship == 1 else .2), 0, 0x40
            masks = [sum(pair) + int(triple)]
            points = [0] + pair_to_indices(pair)
        elif slot in (10, 11, 15, 17):
            four_steps = ship == 2 and slot == 10
            masks = [2, 4, 8, 16] if four_steps else pair
            points = pair_to_indices(masks)
            if ship == 2 and case in ('fours', 'laser-fours', 'four-costs'):
                masks = [30] * len(masks)
                points = [1, 2, 3, 4]
                ammo = {10: 0, 11: 1, 15: 3, 17: 5}[slot] if case == 'four-costs' else 4
            elif four_steps and case in ('pairs', 'magnum-pairs'):
                masks, ammo = [6, 24, 6, 24], 2
            elif (custom_costs or case in ('all', 'laser', 'pairs') or
                  (case == 'four' and four_steps) or (case == 'magnum-pairs' and ship == 2) or
                  (ship == 3 and slot in (10, 11))):
                ammo = len(masks)
                masks = [sum(masks)] * len(masks)
        names = [NAMES.get(slot, 'Other') if i in points else 'Unused' for i in range(8)]
        if ship == 2 and slot in (11, 15, 17) and 3 not in points:
            names[3:5] = ['Laser', 'Laser']
            if case == 'incompatible' and slot == 11:
                names[4] = 'Other'
            if case == 'incompatible' and slot == 15:
                flags = 0x10
            if case == 'incompatible' and slot == 17:
                flags = 0x100
        if case == 'no-points' and ship == 2:
            if slot == 10:
                names[4] = 'Laser'
            if slot == 11:
                # An existing pair must not bypass the check on a width switch.
                masks, ammo = [6, 6], 2
        if case == 'custom' and ship == 2 and slot == 15:
            masks, ammo = [30, 30], 4
            names[3:5] = ['Frag', 'Frag']
        sounds = [f'Sound-{slot}-{i}' for i in range(8)]
        if case == 'custom' and ship == 2 and slot == 15:
            sounds[1] = 'Custom'
        if slot == 0 and laser:
            names = ['homing'] * 8
            sounds[:2] = ['Sound-11-0'] * 2
        if case == 'incompatible' and ship == 0:
            if slot == 7:
                names[0] = 'Laser'
            if slot == 9:
                names[0] = 'Laser'
            if slot == 10:
                masks = [2]
            if slot == 11:
                names[2] = 'Other'
            if slot == 15:
                flags = 0x10
            if slot == 17:
                flags = 0x100
        if case == 'custom' and slot == 11:
            masks, ammo = [sum(pair)] * 2, 2
            sounds[1] = 'Custom'
        if custom_costs:
            if slot == 9:
                energy = omega[ship]
            ammo = rounds.get((ship, slot), ammo)
        waits = [.25 * (i + 1) for i in range(8)]
        stored = masks
        quad = 15 if slot == 0 else 0
        if case.startswith('primary-') and 1 <= slot <= 5:
            masks, stored, waits, sounds, names, flags, cost = primary_cycle(ship, slot, case)
            energy, ammo = (0, cost) if slot == 1 else (cost, 0)
            quad = 30 if slot == 5 else 0
        data += pack('<ff', energy, ammo) + bytes(range(16))
        for i in range(8):
            data += pack('<Bf', stored[i] if i < len(stored) else 0x80, waits[i]) + bytes(range(16))
        data += bytes([len(masks)]) + bytes(range(15))
        data += pack('<H' if version == 6 else '<B', flags) + bytes([quad])
        data += b''.join(map(string, sounds + names))
    return pack('<BI', 6, len(data) + 4) + data


def pair_to_indices(masks):
    return [m.bit_length() - 1 for m in masks]


def cases():
    # Include an opaque overlay page and put the four ships out of UI order.
    for case in ('base', 'omega', 'napalm', 'pairs', 'four', 'all', 'laser', 'incompatible', 'custom',
                 'costs', 'laser-costs', 'adjusted', 'magnum-pairs', 'fours', 'laser-fours',
                 'four-costs', 'no-points', 'primary-base', 'primary-0', 'primary-1', 'primary-2',
                 'primary-3', 'primary-all', 'primary-custom'):
        data = pack('<BI', 5, 7) + b'xyz' + b''.join(ship_page(ship, case) for ship in (3, 1, 0, 2))
        yield f'salvos-{case}.gam', data


if __name__ == '__main__':
    if len(sys.argv) == 2:
        for name, content in cases():
            (Path(sys.argv[1]) / name).write_bytes(content)
    else:
        with ZipFile(Path(__file__).with_name('salvos.zip'), 'w') as archive:
            for name, content in cases():
                archive.writestr(ZipInfo(name), content, compress_type=ZIP_DEFLATED)
