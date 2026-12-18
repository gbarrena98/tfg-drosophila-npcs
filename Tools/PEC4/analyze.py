"""Audit primary and secondary arms, report paired differences and instrument resolution. Python 3.10+."""
import csv
import hashlib
import json
import math
import os
from pathlib import Path
from statistics import mean, median
import sys

from design import materialize, MATRIX

P,F = 'Proportional','Pfl3'
ROOT = Path(__file__).resolve().parents[2]
BANDS = (5,15,30)

def check(ok, msg):
    if not ok:
        raise ValueError(msg)

def read(file):
    with file.open(encoding='utf-8-sig',newline='') as f:
        return list(csv.DictReader(f))

def load(file):
    return json.loads(file.read_bytes())

def write(file, rows):
    with file.open('w',newline='',encoding='utf-8') as f:
        w=csv.DictWriter(f,fieldnames=list(rows[0]),lineterminator='\n')
        w.writeheader()
        for row in rows:
            w.writerow({k:round(v,9) if isinstance(v,float) else v for k,v in row.items()})

def quantile(values,p):
    x=sorted(values)
    q=p*(len(x)-1)
    i=int(q)
    return x[i]+(x[math.ceil(q)]-x[i])*(q-i)

def stats(xs):
    xs=[x for x in xs if x is not None]
    if not xs:
        return {'n':0}
    return dict(n=len(xs),mean=mean(xs),min=min(xs),q25=quantile(xs,.25),median=median(xs),
                q75=quantile(xs,.75),p95=quantile(xs,.95),max=max(xs))

def latency(trace, band):
    n=0
    for i,r in enumerate(trace[500:]):
        n=n+1 if abs(float(r['error_reference_deg']))<band else 0
        if n==25:
            return (i-24)*.02
    return None

def get(r,k):
    return float(r[k]) if r[k]!='' else None

def delta(a,b):
    return None if a is None or b is None else round(b-a,9)

def verify_one(root,c,k,summary,secondary=False):
    cid=c['id']
    folder=root/('filter' if secondary else 'primary')/cid
    config=load(folder/'configuration.json')
    session=load(folder/'session.json')
    role='pec4-filter-control' if secondary else 'pec4-reserved'
    check(config['configurationId']==cid and config['seed']==int(c['seed']) and
          config['datasetRole']==summary['dataset_role']==session['datasetRole']==role and
          session['finalResearchEvaluation']!=secondary and session['disablePfl3FilterAtSwitch']==secondary and
          not session['flywireWeightsUsed'] and not session['controllerTimingEnabled'],cid+' metadata')
    check(config['settings']['dt']==.02 and config['settings']['maxSeconds']==60 and
          config['settings']['tau']==.1 and config['settings']['reorientDegrees']==15,cid+' settings')
    check(summary in read(folder/'summary.csv') and summary['seed']==c['seed'] and
          summary['scenario']==c['scenario'] and summary['controller_timing_enabled']=='false'
          and summary['controller_mean_ms']==summary['controller_p95_ms']=='',cid+' export')
    tr=read(folder/f'trace_{k}.csv')
    event=read(folder/f'events_{k}.csv')
    n=len(tr)
    check(n==int(summary['control_samples']) and abs(n*.02-get(summary,'elapsed_s'))<1e-7,cid+' samples')
    check(all(abs(float(t['time_s'])-i*.02)<1e-7 and abs(float(t['dt_s'])-.02)<1e-7
              for i,t in enumerate(tr)),cid+' sampling')
    success=summary['state']=='Success'
    check(event[-1]['event']=={'Success':'success','Timeout':'timeout','Aborted':'abort'}[summary['state']]
          and (summary['arrival_s']!='')==success,cid+' terminal state')
    check(not success or get(summary,'arrival_s')==get(summary,'elapsed_s')<60,cid+' arrival')
    mae=mean(abs(float(t['error_reference_deg'])) for t in tr)
    check(abs(mae-get(summary,'mae_reference_deg'))<1e-7,cid+' MAE')
    if cid[1]=='C':
        check(tr[499]['waiting_for_switch']=='true' and tr[500]['after_switch']=='true' and
              [float(t['time_s']) for t in event if t['event']=='goal_switch']==[10],cid+' switch')
        check(delta(latency(tr,15),get(summary,'reorientation_s'))==0 if latency(tr,15)!=None else
              summary['reorientation_s']=='',cid+' latency')
        check(abs(mean(abs(float(t['error_reference_deg'])) for t in tr[500:])-get(summary,'mae_after_switch_deg'))<1e-7,cid+' post MAE')
    return tr

def bench(root):
    env=load(root/'environment.json')
    check(env['player'] and env['clock_hz']>0,'Player clock')
    clock=env['clock_hz']
    batches=read(root/'batches.csv')
    calls=read(root/'calls.csv')
    check(len(batches)==120 and len(calls)==60*1024,'Benchmark counts')
    check(all(r['controller']==(P,F)[(i//2+i%2)%2] and int(r['order'])==i%2 and
              int(r['round'])==i//2 and int(r['calls'])==10240 and int(r['ticks'])>0 for i,r in enumerate(batches)),'Pairing')
    check(all(int(r['round'])==i//1024 and int(r['index'])==i%1024 for i,r in enumerate(calls)),'Call order')
    result={'environment':env}
    for k in [P,F]:
        costs=[int(r['ticks'])*1e6/clock/int(r['calls']) for r in batches if r['controller']==k]
        check(len({r['checksum'] for r in batches if r['controller']==k})==1,'Checksum changed')
        samples=[int(r[k])*1e6/clock for r in calls]
        check(min(samples)>=0,'Non-monotonic clock')
        result[k]=dict(batch_us=stats(costs),single_us=stats(samples),zero_fraction=samples.count(0)/len(samples),
                       order_first_us=median(costs[0 if k==P else 1::2]),order_second_us=median(costs[1 if k==P else 0::2]))
    result['ratio_of_means']=result[F]['batch_us']['mean']/result[P]['batch_us']['mean']
    result['ratio_of_medians']=result[F]['batch_us']['median']/result[P]['batch_us']['median']
    return result

def analyze(data):
    main=data/'Unity'
    dot=data/'Dotnet'
    report=data/'Report'
    report.mkdir(parents=True,exist_ok=True)
    for root in [main,dot]:
        check((root/'complete.txt').is_file() and (root/'cases.csv').read_bytes().replace(b'\r\n',b'\n')==materialize(),'Incomplete run')
    costs=bench(main)
    cases=read(MATRIX)
    cross=[]
    sets=[]
    for filename,n in [('primary.csv',180),('filter.csv',30)]:
        a,b=[read(root/filename) for root in [main,dot]]
        check(len(a)==len(b)==n,filename+' count')
        byid={(r['configuration_id'],r['controller']):r for r in a}
        check(len(byid)==n,filename+' duplicate')
        sets.append(byid)
        for x,y in zip(a,b):
            check(all(x[k]==y[k] for k in ['configuration_id','controller','dataset_role','seed']),filename+' order')
            for k in ['state','arrival_s','route_m','collisions','mae_reference_deg','mae_after_switch_deg','reorientation_s']:
                if x[k]==y[k]:
                    continue
                if k!='state' and x[k] and y[k] and abs(float(x[k])-float(y[k]))<=1e-7:
                    continue
                cross.append({'file':filename,'id':x['configuration_id'],'controller':x['controller'],
                              'field':k,'unity':x[k],'dotnet':y[k]})
    primary,controls=sets
    ends={(r['id'],r['controller']):r for r in read(main/'endpoints.csv')}
    rows=[]; changes=[]; ablations=[]
    for c in cases:
        cid=c['id']
        a,b=[primary[cid,k] for k in [P,F]]
        both=a['state']==b['state']=='Success'
        ta,tb=[verify_one(main,c,k,r) for k,r in ((P,a),(F,b))]
        item={key:c[key] for key in ('id','level','variant','side')}
        for tag,r in [('P',a),('F',b)]:
            endpoint=ends[cid,r['controller']]
            check((float(endpoint['distance_to_last_goal_m'])<=.5)==(r['state']=='Success') or r['state']=='Timeout',cid+' endpoint')
            item[tag+'_state']=r['state']
            item[tag+'_distance_m']=float(endpoint['distance_to_last_goal_m'])
            for field in ['arrival_s','route_m','collisions','mae_reference_deg']:
                item[tag+'_'+field]=get(r,field)
        for field in ['arrival_s','route_m','mae_reference_deg']:
            item['delta_'+field]=delta(get(a,field),get(b,field)) if both else None
        item['game_tie']=int(abs(item['delta_arrival_s'])<=.1) if both else None
        # At t=min(end times), use the endpoint for agents whose last sample is t-dt.
        def xy(t,k):
            seq=ta if k==P else tb
            return (get(seq[t],'x_m'),get(seq[t],'z_m')) if t<len(seq) else (get(ends[cid,k],'x'),get(ends[cid,k],'z'))
        item['peak_distance_m']=max(math.dist(xy(t,P),xy(t,F)) for t in range(min(len(ta),len(tb))+1))
        rows.append(item)
        if cid[1]!='C':
            continue
        alt=controls[cid,F]
        tc=verify_one(main,c,F,alt,True)
        check(ta[500]['time_s']==tb[500]['time_s'] and tb[:500]==tc[:500] and
              all(tb[500][k]==tc[500][k] for k in ('x_m','z_m','heading_deg','reference_deg')),cid+' filter history')
        ch={key:c[key] for key in ('id','level','variant','side')}
        for tag,t,r in [('P',ta,a),('F',tb,b)]:
            ch[tag+'_error_deg']=get(t[500],'error_reference_deg')
            ch[tag+'_post_mae_deg']=get(r,'mae_after_switch_deg')
            ch[tag+'_switch_offset_m']=math.hypot(get(t[500],'x_m'),get(t[500],'z_m'))
            for band in BANDS:
                ch[f'{tag}_{band}_s']=latency(t,band)
        for band in BANDS:
            ch[f'delta_{band}_s']=delta(ch[f'P_{band}_s'],ch[f'F_{band}_s'])
        ch['delta_arrival_s']=item['delta_arrival_s']
        ch['delta_post_mae_deg']=delta(ch['P_post_mae_deg'],ch['F_post_mae_deg'])
        changes.append(ch)
        ctl={'id':cid,'original':b['state'],'instant':alt['state']}
        for k in ('arrival_s','reorientation_s','mae_after_switch_deg'):
            ctl['original_'+k]=get(b,k)
            ctl['instant_'+k]=get(alt,k)
            ctl['delta_'+k]=delta(get(b,k),get(alt,k))
        ablations.append(ctl)
    write(report/'pairs.csv',rows)
    write(report/'alignment.csv',changes)
    write(report/'control.csv',ablations)
    if cross:
        write(report/'cross_runtime_differences.csv',cross)
    result=dict(revision=os.getenv('GITHUB_SHA','local'),matrix=hashlib.sha256(materialize()).hexdigest(),
                cross_runtime_fields_over_tolerance=len(cross),benchmark=costs)
    for sc in 'ABC':
        sub=[r for r in rows if r['id'][1]==sc]
        ok=[r for r in sub if r['delta_arrival_s'] is not None]
        result[sc]=dict(P_success=sum(r['P_state']=='Success' for r in sub),
                        F_success=sum(r['F_state']=='Success' for r in sub),both=len(ok),
                        ties=sum(r['game_tie'] for r in ok),delta_arrival_s=stats([r['delta_arrival_s'] for r in ok]))
    result['threshold_met']=result['A']['F_success']>=24
    result['alignment']={k:stats([r[k] for r in changes]) for k in changes[0] if k.startswith('delta')}
    result['filter']={k:stats([r[k] for r in ablations]) for k in ablations[0] if k.startswith('delta')}
    (report/'results.json').write_text(json.dumps(result,indent=2,ensure_ascii=True,allow_nan=False)+'\n',encoding='utf-8')
    print('Validated',len(rows),'primary pairs and',len(ablations),'filter controls')
    # Keep the small numerical tables in the job log as well as in the artifact.
    for name in ('results.json','pairs.csv','alignment.csv','control.csv','cross_runtime_differences.csv'):
        if (report/name).exists():
            print('TABLE_BEGIN',name)
            for line in (report/name).read_text().splitlines():
                print('ROW',line)
            print('TABLE_END',name)
    print('Artifact includes original traces, events, end positions and timing samples.')

if __name__=='__main__':
    analyze(Path(sys.argv[1]))
