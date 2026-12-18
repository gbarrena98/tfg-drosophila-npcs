"""Exploratory diagnostics for the frozen Windows traces. Python 3.10+, optional Matplotlib.
Run: python Tools/PEC4/interpret.py Builds/Study Output --figures
No simulation, new tuning, or inferred participant observations.
"""
import argparse
import csv
import hashlib
import math
from pathlib import Path

KINDS = ('Proportional','Pfl3')
MODELS = ('P','F','I')   # I is PFL3 with filtering turned off at t=10 s
SHA='2360a509f3d6d2aaa63530ac729d457b6d7d96af890fd3813605c8a9f5735f0d'
ANGLES=(40,70,105,140,170)

def verify(ok, msg):
    if not ok:
        raise ValueError(msg)

def read(path):
    with path.open(newline='',encoding='utf-8-sig') as f:
        return list(csv.DictReader(f))

def write(path,rows):
    with path.open('w',newline='',encoding='utf-8') as f:
        w=csv.DictWriter(f,fieldnames=list(rows[0]),lineterminator='\n')
        w.writeheader()
        for r in rows:
            w.writerow({k:round(x,9) if isinstance(x,float) else x for k,x in r.items()})

def quartile(x,p):
    v=sorted(x)
    pos=p*(len(v)-1)
    lo=int(pos)
    return v[lo]+(pos-lo)*(v[math.ceil(pos)]-v[lo])

def check_traces(u):
    h=hashlib.sha256()
    paths=sorted(u.glob('*/*/trace_*.csv'),key=lambda p:p.relative_to(u).as_posix())
    for p in paths:
        h.update(p.relative_to(u).as_posix().encode()+b'\n')
        h.update(p.read_bytes().replace(b'\r\n',b'\n'))
    verify(len(paths)==210 and h.hexdigest()==SHA,'Expected the archived Windows traces, including the 30 controls.')

def windows(errors,degrees,count=25):
    length=longest=0
    end=None
    for j,e in enumerate(errors):
        length=length+1 if e<degrees else 0
        longest=max(longest,length)
        if length==count and end is None:
            end=j+1  # end of the 25th interval, not its left endpoint
    return longest,end

def crossings(u,aligned,cases):
    data=[]
    for a in aligned:
        cid=a['id']
        source=cases[cid]
        end={m:round(50*float(source[m+'_arrival_s'])) for m in 'PF'}
        # The off-filter variant is matched with the same proportional trial.
        for model in MODELS:
            root=u/('filter' if model=='I' else 'primary')/cid
            name=KINDS[0 if model=='P' else 1]
            tr=read(root/('trace_'+name+'.csv'))
            verify(tr[500]['time_s']=='10' and tr[500]['after_switch']=='true' and
                   tr[499]['after_switch']=='false' and
                   all(abs(float(s['time_s'])-i*.02)<1e-7 and float(s['dt_s'])==.02 for i,s in enumerate(tr)),cid)
            sm=next(t for t in read(root/'summary.csv') if t['controller']==name)
            n=len(tr)
            verify(sm['state']=='Success' and abs(float(sm['arrival_s'])-n*.02)<1e-7,cid+' incomplete')
            if model in end:
                verify(end[model]==n,cid+' endpoint')
            stop=min(end['P'],n if model=='I' else end['F'])
            errors=[abs(float(s['error_reference_deg'])) for s in tr[500:]]
            best=min(max(errors[j:j+25]) for j in range(len(errors)-24))
            for band in (4,5,6,15,30):
                longest,hit=windows(errors,band)
                tick=500+hit if hit is not None else None
                if model!='I' and band in (5,15,30):
                    target=a[f'{model}_{band}_s']
                    verify((target=='' and hit is None) or
                        (target!='' and hit is not None and abs(float(target)-(hit-25)*.02)<1e-7),cid+' band')
                data.append(dict(id=cid,turn=int(a['level']),distance=int(a['variant']),side=a['side'],
                          model=model,band_deg=band,arrival_s=n*.02,first_arrival_s=stop*.02,
                          longest_s=longest*.02,confirmed_s=tick*.02 if tick else None,
                          margin_own_s=(n-tick)*.02 if tick else None,margin_first_s=(stop-tick)*.02 if tick else None,
                          within_own=int(tick is not None and tick<=n),strictly_before_first=int(tick is not None and tick<stop),
                          min_abs_error_deg=min(errors),best_25step_max_deg=best))
    return data

def navigation(u,cases):
    ends={(e['id'],e['controller']):(float(e['x']),float(e['z'])) for e in read(u/'endpoints.csv')}
    output=[]
    for cid,pair in cases.items():
        if not cid.startswith('FB'):
            continue
        for k,m in zip(KINDS,'PF'):
            tr=read(u/'primary'/cid/f'trace_{k}.csv')
            xy=[(float(r['x_m']),float(r['z_m'])) for r in tr]+[ends[cid,k]]
            ds=[math.dist(p,q) for p,q in zip(xy,xy[1:])]
            dt=[float(r['dt_s']) for r in tr]
            es=[abs(float(r['error_reference_deg'])) for r in tr]
            def avg(w):
                return sum(x*y for x,y in zip(w,es))/sum(w)
            verify(abs(sum(ds)-float(pair[m+'_route_m']))<1e-7 and abs(avg(dt)-float(pair[m+'_mae_reference_deg']))<1e-7,
                   'Distance or MAE discrepancy '+cid)
            output.append(dict(id=cid,model=m,layout=pair['level'],side=pair['side'],state=pair[m+'_state'],
                time_mae_deg=avg(dt),path_mae_deg=avg(ds),route_m=sum(ds),remaining_m=float(pair[m+'_distance_m']),
                peak_separation_m=float(pair['peak_distance_m'])))
    return output

def report(study,dest,plots):
    u=study/'Unity'
    check_traces(u)
    pairs=read(study/'Report'/'pairs.csv')
    cases={s['id']:s for s in pairs}
    matched=read(study/'Report'/'alignment.csv')
    verify(len(pairs)==len(cases)==90 and len({a['id'] for a in matched})==30,'Study size')
    sample=crossings(u,matched,cases)
    nav=navigation(u,cases)
    outcomes=[]
    for s in ('FA','FB','FC','F'):
        all_cases=[t for t in pairs if t['id'].startswith(s)]
        success=[t for t in all_cases if t['P_state']==t['F_state']=='Success']
        d=[round((float(t['F_arrival_s'])-float(t['P_arrival_s']))*50) for t in success]
        verify(all((abs(x)<=5)==(t['game_tie']=='1') for x,t in zip(d,success)),'Game rule')
        row=dict(family=s if s!='F' else 'Total',pairs=len(all_cases),complete=len(d),
               P_strict=sum(x>0 for x in d),same_step=d.count(0),F_strict=sum(x<0 for x in d),
               P_game=sum(x>5 for x in d),tie=sum(abs(x)<=5 for x in d),F_game=sum(x< -5 for x in d))
        for name in ('delta_arrival_s','delta_route_m','delta_mae_reference_deg','peak_distance_m'):
            v=[float(t[name]) for t in success]
            for suffix,q in [('min',0),('q1',.25),('median',.5),('q3',.75),('max',1)]:
                row[name+'_'+suffix]=quartile(v,q)
        outcomes.append(row)
    b=[]
    for m in 'PF':
        for state in ('Success','Timeout'):
            g=[t for t in nav if t['model']==m and t['state']==state]
            row=dict(model=m,state=state,n=len(g))
            for key in ('time_mae_deg','path_mae_deg','remaining_m','peak_separation_m'):
                v=[t[key] for t in g]
                for suffix,q in [('q1',.25),('median',.5),('q3',.75),('max',1)]:
                    row[key+'_'+suffix]=quartile(v,q)
            b.append(row)
    c=[]
    for m in MODELS:
        for dist in (3,6,9):
            for band in (4,5,6,15,30):
                g=[r for r in sample if (r['model'],r['distance'],r['band_deg'])==(m,dist,band)]
                verify(len(g)==10,'Missing distance group')
                c.append(dict(model=m,distance_m=dist,band_deg=band,n=len(g),
                    own=sum(r['within_own'] for r in g),prior_to_first=sum(r['strictly_before_first'] for r in g),
                    min_longest_s=min(r['longest_s'] for r in g),max_longest_s=max(r['longest_s'] for r in g),
                    min_best_25_deg=min(r['best_25step_max_deg'] for r in g),
                    max_best_25_deg=max(r['best_25step_max_deg'] for r in g)))
    # Paired differences across the observed design, not repeated random trials.
    fixed=[a for a in sample if a['distance']==3 and a['band_deg']==5]
    for m in MODELS:
        sample_m=[r for r in fixed if r['model']==m]
        verify(sum(r['within_own'] for r in sample_m)==(10 if m=='F' else 0),'Eligibility')
        verify(sum(r['strictly_before_first'] for r in sample_m)==(8 if m=='F' else 0),'Common deadline')
        for row in sample_m:
            mirror=next(t for t in sample_m if t['turn']==row['turn'] and t['side']!=row['side'])
            verify(all(row[key]==mirror[key] for key in ('arrival_s','confirmed_s','longest_s','margin_first_s')),'Mirror')
    dest.mkdir(exist_ok=True,parents=True)
    for name,data in [('llegadas',outcomes),('obstaculos',nav),('errores_B',b),('ventanas_C',sample),('cobertura_C',c)]:
        write(dest/(name+'.csv'),data)
    if plots:
        from figures import render
        render(study,dest,sample,b,matched)
    print('Verified 90 pairs, 60 obstacle runs and 450 window calculations on 90 goal-switch runs.')
    print('Source SHA-256 (210 canonical trace files):',SHA)

if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('study',type=Path)
    parser.add_argument('dest',type=Path)
    parser.add_argument('--figures',action='store_true')
    args=parser.parse_args()
    report(args.study,args.dest,args.figures)
