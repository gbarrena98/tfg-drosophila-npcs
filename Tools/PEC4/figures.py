"""Plots for interpret.py. Each chart is drawn from the exported measurements."""
from statistics import median
import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt
from matplotlib.ticker import FuncFormatter

INK='#20364A'
LIGHT='#D7E1E8'
ORANGE='#A5500B'
TEAL='#007A88'
VIOLET='#69578B'
GREY='#54677A'
ANGLES=[40,70,105,140,170]

def num(x, digits=2, sign=False):
    if abs(x)<1e-8:
        return '0'
    return (('+' if sign and x>0 else '')+f'{x:.{digits}f}').replace('.',',').replace('-','−')

def setup(h=3.1, left=.095, bottom=.17):
    fig,ax=plt.subplots(figsize=(8.5,h))
    fig.subplots_adjust(left=left,right=.973,top=.83,bottom=bottom)
    for spine in ax.spines.values(): spine.set_visible(False)
    ax.tick_params(length=0,pad=6)
    ax.set_axisbelow(True)
    return fig,ax

def save(fig,ax,dest,name,cols=2):
    fig.legend(*ax.get_legend_handles_labels(),loc='upper center',bbox_to_anchor=(.53,1.013),
               frameon=False,ncol=cols,handlelength=1.8,columnspacing=2.2,handletextpad=.6)
    fig.savefig(dest/(name+'.png'),dpi=300,facecolor='white')
    fig.savefig(dest/(name+'.svg'),metadata={'Date':None},facecolor='white')
    plt.close(fig)

def render(study,dest,sample,b,matched):
    plt.rcParams.update({'font.family':'DejaVu Sans','font.size':11.5,'legend.fontsize':11.6,
        'text.color':INK,'axes.labelcolor':INK,'xtick.color':INK,'ytick.color':INK,
        'axes.unicode_minus':True,'svg.hashsalt':'pec4-dnl','svg.fonttype':'path'})
    fig,ax=setup(3.66,.13,.21)
    ax.xaxis.grid(True,color=LIGHT,lw=.7)
    ax.axvline(0,color=GREY,lw=1.2)
    for i,angle in enumerate(ANGLES):
        subset=[r for r in matched if int(r['level'])==angle]
        for field,y,color,symbol,title in [('delta_15_s',4-i+.135,TEAL,'o','Reorientación a 15°'),
                                           ('delta_arrival_s',4-i-.135,ORANGE,'s','Llegada a la meta')]:
            value=median(float(x[field]) for x in subset)
            ax.plot([0,value],[y,y],color=color,lw=2,solid_capstyle='round')
            ax.plot(value,y,ls='',marker=symbol,ms=7.8,color=color,label=title if i==0 else None)
            ax.text(value+(-.021 if value<0 else .021),y,num(value,2,True),color=color,fontsize=10.7,
                    ha='right' if value<0 else 'left',va='center',weight='bold')
    ax.set_xlim(-.29,.76);ax.set_ylim(-.48,4.48)
    ax.set_yticks(range(5),[f'{a}°' for a in ANGLES[::-1]])
    ax.set_xticks([-.2,0,.2,.4,.6]);ax.xaxis.set_major_formatter(FuncFormatter(lambda x,p:num(x,1)))
    ax.set_xlabel('Mediana de la diferencia en segundos  (PFL3 − proporcional)',labelpad=9)
    save(fig,ax,dest,'12_giro_y_llegada')

    fig,ax=setup(3.65,.16,.205)
    ax.xaxis.grid(True,color=LIGHT,lw=.8)
    for i,(metric,model) in enumerate([('time','P'),('time','F'),('path','P'),('path','F')]):
        group=[s for s in b if s['model']==model]
        y=[3.5,2.6,1.2,.3][i]
        get=lambda name:next(s[metric+'_mae_deg_median'] for s in group if s['state']==name)
        a,c=get('Success'),get('Timeout')
        ax.plot([a,c],[y,y],color='#AFBFC9',lw=2.8)
        for val,marker,color,label in ((a,'o',TEAL,'Llegadas (20)'),(c,'D',VIOLET,'Bloqueos (10)')):
            ax.plot([val],[y],color=color,marker=marker,ms=8,ls='',label=label if i==0 else None)
            ax.text(val+(-.19 if val==min(a,c) else .19),y,num(val)+'°',ha='right' if val==min(a,c) else 'left',
                    va='center',weight='bold',color=color,fontsize=11.4)
    ax.axhline(1.92,c=LIGHT,lw=1.2,ls='--')
    ax.text(9.78,3.05,'Por tiempo',ha='right',va='center',color=GREY,fontsize=10.8)
    ax.text(.15,.75,'Por distancia',ha='left',va='center',color=GREY,fontsize=10.8)
    ax.set_ylim(-.28,4.07);ax.set_xlim(-.5,10.05)
    ax.set_yticks([3.5,2.6,1.2,.3],['Proporcional','PFL3','Proporcional','PFL3'])
    ax.set_xlabel('Mediana del error absoluto medio respecto al desvío o rumbo directo (°)',labelpad=9)
    save(fig,ax,dest,'13_error_y_movimiento')

    def getv(angle,model):
        hits=[s for s in sample if s['turn']==angle and s['model']==model and s['band_deg']==5 and s['distance']==3]
        assert len(hits)==2 and hits[0]['longest_s']==hits[1]['longest_s']
        return hits[0]
    fig,ax=setup(3.74,.107,.205)
    ax.yaxis.grid(True,color=LIGHT,lw=.7)
    ax.set_xlim(-.62,4.62);ax.set_ylim(0,1.018)
    for model,shift,color,label in [('F',-.185,TEAL,'PFL3 con filtro'),('I',.185,VIOLET,'PFL3 sin filtro desde el cambio')]:
        values=[getv(a,model)['longest_s'] for a in ANGLES]
        ax.bar([i+shift for i in range(5)],values,width=.32,color=color,label=label)
        for i,v in enumerate(values):
            ax.text(i+shift,v-.035 if v>=.25 else v+.035,num(v),ha='center',
                    va='top' if v>=.25 else 'bottom',fontsize=11,color='white' if v>=.25 else color,weight='bold')
    ax.axhline(.5,c=INK,ls=(0,(4,2)),lw=1.4)
    ax.set_yticks([0,.25,.5,.75,1]);ax.yaxis.set_major_formatter(FuncFormatter(lambda x,p:num(x)))
    ax.set_xticks(range(5),[f'{i}°' for i in ANGLES])
    ax.set_ylabel('Duración continua (s)',labelpad=8)
    ax.set_xlabel('Giro con la segunda baliza a 3 m',labelpad=8)
    save(fig,ax,dest,'14_filtro_y_precision')

    fig,ax=setup(3.62,.115,.215)
    ax.xaxis.grid(True,color=LIGHT,lw=.75)
    ax.axvline(0,color=GREY,lw=1.35)
    for i,angle in enumerate(ANGLES):
        f=getv(angle,'F')
        for key,color,y,marker,title in [('margin_own_s',TEAL,4-i+.14,'o','Hasta la llegada de PFL3'),
                                        ('margin_first_s',ORANGE,4-i-.14,'s','Hasta la primera llegada')]:
            val=f[key]
            ax.plot([0,val],[y,y],lw=2.3,color=color)
            ax.plot(val,y,ls='',marker=marker,ms=7.5,color=color,label=title if i==0 else None)
            ax.text(val+(.018 if val>=0 else -.018),y,num(val,2,True),ha='left' if val>=0 else 'right',va='center',
                color=color,weight='bold',fontsize=10.8)
    ax.set_xlim(-.365,.49);ax.set_ylim(-.52,4.52)
    ax.set_yticks(range(5),[f'{i}°' for i in ANGLES[::-1]])
    ax.set_xticks([-.3,-.2,-.1,0,.1,.2,.3,.4])
    ax.xaxis.set_major_formatter(FuncFormatter(lambda x,p:num(x,1)))
    ax.set_xlabel('Tiempo desde la confirmación a 5° hasta el fin elegido (s)',labelpad=9)
    save(fig,ax,dest,'15_instante_de_cierre')
