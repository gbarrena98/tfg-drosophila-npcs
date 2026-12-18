"""Write or verify the frozen test matrix without calling the navigation code. Python 3.10+."""
import argparse
import csv
import hashlib
import io
import math
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
MATRIX = ROOT / 'Validation' / 'PEC4' / 'cases.csv'
HEADER = ('id','seed','scenario','level','variant','side','sx','sz','gx','gz',
          'g2x','g2z','heading_deg','change_s','obstacles')
# Discs are (x,z,r). Rectangles are (x,z,width,depth), in metres.
# All five layouts leave a free external route via x=6.5 between the two ends.
LAYOUTS = (
    ((.45,0,1.15),),
    ((-.65,-3.25,.94),(.53,0,1.03),(-.76,3.2,1.03)),
    ((-1.9,-2.6,4.85,.56),(1.65,2.1,4.7,.65)),
    ((.34,-3.9,.75),(-2.15,-.3,3.8,.65),(1.7,-.3,1.38),(0,3.65,1.15)),
    ((-1.7,.05,.40,4.0),(1.7,.05,.40,4.0),(0,2.27,3.8,.44)),
)
ANGLES_A = (15,55,95,140,175)
ANGLES_C = (40,70,105,140,170)

def number(x):
    return str(0 if abs(x)<1e-9 else round(x,9))

def design():
    for family in range(3):
        for i in range(30):
            level,variant,side = i//6,(i//2)%3,(-1,1)[i%2]
            seed = 417000+100*family+i
            # The two members of a mirror pair have the same unsigned setup.
            group = (seed-417000-100*family)//2
            gx2=gz2=0
            change=-1
            pieces=[]
            if family==0:
                level_value = ANGLES_A[level]
                v = (5,10,15)[variant]
                bearing = (group*67+17)%161 - 80
                gx = side*.5*v*math.sin(math.radians(bearing))
                gz = .5*v*math.cos(math.radians(bearing))
                sx,sz = -gx,-gz
                heading = (side*(bearing-level_value)+180)%360-180
            elif family==1:
                level_value = level+1
                v = (-48,0,64)[variant]
                heading = v*side
                sx,gx = -.30*side,-.30*side
                sz,gz = -7,7
                for x,z,*size in LAYOUTS[level]:
                    x = side*x
                    hx,hz = (size*2 if len(size)==1 else [u/2 for u in size])
                    if abs(x)+hx+.45>=6.5 or abs(z)+hz+.45>=7:
                        raise ValueError('No proof of a clear external corridor')
                    pieces.append(':'.join(map(number,[x,z,*size])))
            else:
                level_value = ANGLES_C[level]
                v = (3,6,9)[variant]
                sx,sz,gx,gz = 0,-6,0,.49
                heading,change = 0,10
                gx2 = side*v*math.sin(math.radians(level_value))
                gz2 = v*math.cos(math.radians(level_value))
            if max(map(abs,[sx,sz,gx,gz,gx2,gz2]))>9.75:
                raise ValueError('Outside the arena')
            yield [f'F{"ABC"[family]}-{i:02}',seed,family,level_value,v,side,
                   *map(number,(sx,sz,gx,gz,gx2,gz2,heading,change)),'|'.join(pieces)]

def materialize():
    rows = list(design())
    if len(rows)!=90 or any(len({r[k] for r in rows})!=90 for k in [0,1]):
        raise ValueError('Identifiers and seeds must be unique')
    if len({tuple(r[6:]) for r in rows})!=90:
        raise ValueError('Repeated test geometry and heading')
    pilot = ROOT/'Assets'/'Resources'/'Configurations'
    if pilot.is_dir():
        import json
        old=[json.loads(p.read_bytes()) for p in pilot.glob('*.json')]
        if {d['seed'] for d in old} & {r[1] for r in rows}:
            raise ValueError('Reused pilot seed')
        for r in rows:
            # Every pilot layout has different initial/goal coordinates or heading.
            if any(d['scenario']==r[2] and all(abs(a-float(b))<1e-7 for a,b in zip(
                    (d['start']['x'],d['start']['z'],d['goal']['x'],d['goal']['z'],d['initialHeading']),
                    r[6:10]+[r[12]])) for d in old):
                raise ValueError('Reused pilot starting conditions')
    f = io.StringIO()
    w = csv.writer(f,lineterminator='\n')
    w.writerow(HEADER)
    w.writerows(rows)
    return f.getvalue().encode('ascii')

if __name__=='__main__':
    ap=argparse.ArgumentParser(description=__doc__)
    ap.add_argument('--create',action='store_true',help='Only creates a missing matrix. Never overwrites one.')
    args=ap.parse_args()
    payload=materialize()
    if args.create:
        MATRIX.parent.mkdir(exist_ok=True,parents=True)
        with MATRIX.open('xb') as f:
            f.write(payload)
    if MATRIX.read_bytes().replace(b'\r\n',b'\n')!=payload:
        raise SystemExit('Frozen cases differ from the design')
    print('90 matched cases, 45 mirrored pairs. SHA256 (LF)',hashlib.sha256(payload).hexdigest())
