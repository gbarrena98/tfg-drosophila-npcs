"""Secondary descriptive tables and optional figures from the archived Windows run.
Run: python Tools/review_pec4.py Builds/Study Results/Review --figures
The CSV calculations use only Python 3.10+. Figures require Matplotlib.
"""
from pathlib import Path
from statistics import median, mean
import argparse
import csv
import json
import math

K = ('Proportional','Pfl3')

def check(condition, message):
    if not condition:
        raise ValueError(message)

def read(path):
    with path.open(encoding='utf-8-sig',newline='') as f:
        return list(csv.DictReader(f))

def write(path, rows):
    with path.open('w',encoding='utf-8',newline='') as f:
        w=csv.DictWriter(f,fieldnames=list(rows[0]),lineterminator='\n')
        w.writeheader()
        for r in rows:
            w.writerow({k:round(v,9) if isinstance(v,float) else v for k,v in r.items()})

def vector(row):
    return (float(row['x_m']),float(row['z_m']))

def window(trace, band=5):
    n=0; maximum=0; first=None
    for r in trace:
        if r['after_switch']=='false':
            continue
        n=n+1 if abs(float(r['error_reference_deg']))<band else 0
        maximum=max(n,maximum)
        if n>=25 and first is None:
            first=round(float(r['time_s'])-.48,9)
    return maximum*.02,first

def review(study, dest):
    u=study/'Unity'; dest.mkdir(exist_ok=True,parents=True)
    ends={(t['id'],t['controller']):(float(t['x']),float(t['z'])) for t in read(u/'endpoints.csv')}
    pairs=read(study/'Report/pairs.csv')
    align=read(study/'Report/alignment.csv')
    controls=read(study/'Report/control.csv')
    check(len(pairs)==90 and len(align)==len(controls)==30,'Incomplete archive')
    for data in [pairs,align,controls]:
        for left,right in zip(data[::2],data[1::2]):
            for key in left:
                if key in ['id','side','P_error_deg','F_error_deg']:
                    continue
                if left[key]!=right[key]:
                    check(abs(float(left[key])-float(right[key]))<1e-7, 'Mirror difference '+key)
    # Descriptive diagnostics. Final position enters the displacement, not the angular window.
    tables={s:[] for s in 'ABC'}
    for pair in pairs:
        cid=pair['id']
        for label,k in zip('PF',K):
            tr=read(u/'primary'/cid/f'trace_{k}.csv')
            end=ends[cid,k]
            path=[vector(t) for t in tr]+[end]
            length=sum(math.dist(a,b) for a,b in zip(path,path[1:]))
            check(abs(length-float(pair[label+'_route_m']))<1e-7,'Distance '+cid)
            record=dict(id=cid,controller=k,level=int(pair['level']),variant=int(pair['variant']))
            if cid[1]=='A':
                record.update(first_turn_abs_deg_s=abs(float(tr[0]['omega_deg_s'])),
                              first_under_90_s=next(float(x['time_s']) for x in tr if abs(float(x['error_reference_deg']))<90))
            elif cid[1]=='B':
                record.update(state=pair[label+'_state'],mae_deg=float(pair[label+'_mae_reference_deg']))
                if record['state']=='Timeout':
                    last=max(i for i,pos in enumerate(path) if math.dist(end,pos)>1e-5)
                    stop=(last+1)*.02
                    tail=tr[-500:]
                    record.update(final_stationary_s=60-stop,
                                  final10_max_offset_m=max(math.dist(end,vector(t)) for t in tail),
                                  final10_requested_m_s=mean(float(t['speed_m_s']) for t in tail),
                                  final10_reference_mae_deg=mean(abs(float(t['error_reference_deg'])) for t in tail),
                                  final10_direct_goal_mae_deg=mean(abs(float(t['error_goal_deg'])) for t in tail))
                else:
                    record.update(final_stationary_s=None,final10_max_offset_m=None,final10_requested_m_s=None,
                                  final10_reference_mae_deg=None,final10_direct_goal_mae_deg=None)
            else:
                longest,first=window(tr)
                record.update(turn_at_switch_abs_deg_s=abs(float(tr[500]['omega_deg_s'])),
                              max_dwell_5_s=longest,first_5_absolute_s=first,
                              confirmed_5_absolute_s=None if first is None else first+.5,
                              arrival_s=float(pair[label+'_arrival_s']))
            tables[cid[1]].append(record)
    for sc,table in tables.items():
        write(dest/f'diagnostic_{sc}.csv',table)
    out=[]
    for level in sorted({int(r['level']) for r in align}):
        sub=[r for r in align if int(r['level'])==level]
        row=dict(turn_deg=level,cases=len(sub))
        for name in ('delta_30_s','delta_15_s','delta_5_s','delta_arrival_s','delta_post_mae_deg'):
            vals=[float(r[name]) for r in sub if r[name]]
            row['n_'+name]=len(vals)
            row['median_'+name]=median(vals) if vals else None
        for name in ('delta_arrival_s','delta_reorientation_s'):
            row['median_filter_off_'+name]=median(float(r[name]) for r in controls if r['id'] in {s['id'] for s in sub})
        out.append(row)
    write(dest/'turns_C.csv',out)
    print('Checked reflected pairs, reconstructed paths and windows for the archived evaluation.')

def plots(study,dest):
    import matplotlib
    matplotlib.use('Agg')
    from matplotlib import pyplot as plt
    from matplotlib.ticker import FuncFormatter
    series=[('Proportional','Proporcional','#B76009','-'),('Pfl3','PFL3','#027C94',(0,(4,1.5)))]
    ink='#263B4C'
    plt.rcParams.update({'font.family':'DejaVu Sans','font.size':10.7,
                        'text.color':ink,'axes.labelcolor':ink,'xtick.color':ink,'ytick.color':ink})
    def canvas(xlim,ylim,xt,yt,xlabel,ylabel):
        fig,ax=plt.subplots(figsize=(8,3.14))
        fig.subplots_adjust(left=.09,right=.975,bottom=.218,top=.825)
        ax.spines[['top','right','left']].set_visible(False)
        ax.spines['bottom'].set_color('#B7C6CF')
        ax.tick_params(length=0,pad=5)
        ax.yaxis.grid(True,color='#E0E8EB',linewidth=.75)
        ax.set_axisbelow(True)
        ax.set_xlim(*xlim);ax.set_ylim(*ylim)
        ax.set_xticks(xt);ax.set_yticks(yt)
        ax.xaxis.set_major_formatter(FuncFormatter(lambda x,pos: ('%g'%x).replace('.',',')))
        ax.set_xlabel(xlabel,labelpad=6)
        ax.set_ylabel(ylabel,labelpad=6)
        return fig,ax
    def export(fig,ax,name):
        fig.legend(*ax.get_legend_handles_labels(),ncol=2,loc='upper center',bbox_to_anchor=(.54,1.022),
                   frameon=False,handlelength=3)
        fig.savefig(dest/(name+'.png'),dpi=320,facecolor='white')
        plt.close(fig)
    def trace(case,k):
        return read(study/'Unity'/'primary'/case/f'trace_{k}.csv')
    fig,ax=canvas((0,3),(0,182),[0,.5,1,1.5,2,2.5,3],[0,45,90,135,180],
                  'Tiempo desde la salida (s)','Error absoluto (°)')
    ax.axhline(90,color='#889CA8',ls=':',lw=1.2)
    for k,label,c,style in series:
        tr=trace('FA-27',k)[:151]
        t=[float(r['time_s']) for r in tr]
        y=[abs(float(r['error_reference_deg'])) for r in tr]
        ax.plot(t,y,lw=2.3,color=c,ls=style,label=label)
        j=next(i for i,v in enumerate(y) if v<90)
        ax.scatter(t[j],y[j],s=35,color=c,zorder=5)
        ax.annotate(('%.2f s'%t[j]).replace('.',','),(t[j],y[j]),xytext=(9,7),textcoords='offset points',color=c)
    export(fig,ax,'FA-27')
    fig,ax=canvas((3.6,7),(-.04,1.75),[3.6,4,4.5,5,5.5,6,6.5,7],[0,.5,1,1.5],
                  'Tiempo desde la salida (s)','Velocidad (m/s)')
    ax.yaxis.set_major_formatter(FuncFormatter(lambda x,pos: ('%g'%x).replace('.',',')))
    tr=trace('FB-27','Pfl3')
    t=[float(x['time_s']) for x in tr[:-1]]
    v=[math.dist(vector(a),vector(b))/.02 for a,b in zip(tr,tr[1:])]
    ax.plot(t,[float(r['speed_m_s']) for r in tr[:-1]],color='#66798C',lw=2.2,label='Velocidad solicitada')
    ax.plot(t,v,color='#027C94',lw=2.3,ls=(0,(4,1.5)),label='Avance efectivo de PFL3')
    ax.text(5.24,.3,'El NPC queda detenido',color='#006881')
    export(fig,ax,'FB-27')
    fig,ax=canvas((11,12.32),(0,25.3),[11,11.2,11.4,11.6,11.8,12,12.2,12.32],[0,5,10,15,20,25],
                  'Tiempo de simulación (s)','Error absoluto (°)')
    tr=trace('FC-13','Pfl3')
    first=window(tr)[1]
    ax.axhspan(0,5,color='#E4F3F5',zorder=0)
    ax.axhline(5,ls=':',lw=1.1,color='#537C83')
    for k,label,c,style in series:
        tr=trace('FC-13',k)[550:]
        ax.plot([float(r['time_s']) for r in tr],[abs(float(r['error_reference_deg'])) for r in tr],label=label,color=c,ls=style,lw=2.35)
    for x in [first,first+.5]:
        ax.vlines(x,0,17.5,linestyles=':',linewidth=1.1,color='#027C94')
    ax.annotate('',xy=(first,16.0),xytext=(first+.5,16.0),arrowprops=dict(arrowstyle='<->',color='#027C94',lw=1.2))
    ax.text(first+.25,18,'0,5 s por debajo de 5°',ha='center',color='#006881',size=10.5)
    ax.text(first+.25,22,'11,62 a 12,12 s',ha='center',color='#006881',size=10.5)
    export(fig,ax,'FC-13')

if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('study',type=Path);p.add_argument('dest',type=Path)
    p.add_argument('--figures',action='store_true')
    args=p.parse_args()
    review(args.study,args.dest)
    if args.figures:
        plots(args.study,args.dest)
