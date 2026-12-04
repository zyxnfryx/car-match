"""Nov 10 batch (Rounds 4-6), applied once to levels.json. Re-running is a no-op.

- L10 / L20: no lift before the lift is taught. L10's lift limes move into a tunnel at the
  back of lane 2 (tunnel was taught on L6); L20's into a second side lot.
- L13: the friendly bait level ("Tricky Pair") replaces Rooftop Bay (a plain 9-car repeat).
- L21: a breather after the L20 spike. The lift lesson moves to L22.
- L25: Hilltop Yard (kid-sim score 0) is the easy level right before the mystery-box intro on L26.
  Harbor Bay (old L25, three covered cars + lift + side, kid-sim spike) is retired.
- L37/L38 and L42/L43 swap, and L46-49 become old 46, 48, 49, 47, so every kid-sim spike
  in L1-50 is followed by a breather (and Super Hard L40/L50 still top their neighbors).
- Every level gets an "idea" tag; early two-fork levels get a "tidy" bar peak.
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
import levels_io as io

d = io.load()
L = d['levels']
ids = [l['id'] for l in L]
if 'lot-103' in ids:
    print('already applied'); sys.exit(0)

by = {l['id']: l for l in L}

# L10: lift -> tunnel at the back of lane 2.
l10 = by['lot-010']
l10.pop('garages', None)
l10['lanes'][2].append('tunnel:lime,lime,lime')

# L20: lift -> a second side lot on the right edge.
l20 = by['lot-020']
l20.pop('garages', None)
l20['sides'].append({'lane': 2, 'at': 0, 'cars': ['lime', 'lime', 'lime']})

bait = {
    'id': 'lot-103', 'title': 'Tricky Pair',
    'blurb': 'Two cars match at the exit. Is that the best first move?',
    'lanes': [['amber', 'coral', 'lime', 'teal'], ['amber', 'lime', 'teal', 'coral'], ['coral', 'teal', 'lime', 'amber']],
    'bait': True,
}
breather = {
    'id': 'lot-101', 'title': 'Easy Street', 'blurb': '',
    'lanes': [['teal', 'coral', 'amber'], ['coral', 'amber', 'teal'], ['amber', 'teal', 'coral']],
}

order = ids[:]
order[order.index('lot-013')] = 'lot-103'
order.remove('lot-025')
i21 = order.index('lot-021')
order.insert(i21, 'lot-101')          # breather at 21, Underground slides to 22
i42, i43 = order.index('lot-042'), order.index('lot-043')
order[i42], order[i43] = order[i43], order[i42]
i37, i38 = order.index('lot-037'), order.index('lot-038')
order[i37], order[i38] = order[i38], order[i37]
i46 = order.index('lot-046')
order[i46:i46 + 4] = ['lot-046', 'lot-048', 'lot-049', 'lot-047']

by['lot-103'] = bait
by['lot-101'] = breather
assert len(order) == 100, len(order)
L2 = [by[i] for i in order]

IDEAS = {
    1: 'match-three', 2: 'pick-order', 3: 'new-color', 4: 'covered', 5: 'side-lot', 6: 'tunnel',
    7: 'four-colors', 8: 'mixed-lanes', 9: 'deeper-lanes', 10: 'spike', 11: 'long-lanes',
    12: 'covered-deep', 13: 'bait', 14: 'covered-trio', 15: 'covered-crowd', 16: 'side-lot-again',
    17: 'side-lot-queue', 18: 'side-lot-high', 19: 'side-lot+covered', 20: 'spike', 21: 'breather',
    22: 'lift', 23: 'lift+side-lot', 24: 'lift-high', 25: 'breather', 26: 'box',
}

def mechs(l):
    cells = [c for lane in l['lanes'] for c in lane]
    m = []
    if any(c.startswith('?') for c in cells): m.append('covered')
    if l.get('sides'): m.append('side-lot')
    if any(c.startswith('tunnel:') for c in cells): m.append('tunnel')
    if l.get('garages'): m.append('lift')
    if any(c.startswith('box:') for c in cells): m.append('box')
    return m

for n, l in enumerate(L2, 1):
    if n % 10 == 0:
        l['tier'] = 'superhard'
    else:
        l.pop('tier', None)
    if n in IDEAS:
        l['idea'] = IDEAS[n]
    elif n % 10 == 0:
        l['idea'] = 'spike'
    else:
        l['idea'] = 'combo:' + '+'.join(mechs(l)) if mechs(l) else 'combo'

# Two-fork levels: kid-sim usually wins with a fuller bar than the tidy line needs.
TIDY = {8: 3, 9: 4, 17: 2}
for n, peak in TIDY.items():
    L2[n - 1]['tidy'] = peak

# Lift intro text follows the lesson to L22.
d['levels'] = L2
io.save(d)
print('applied')
