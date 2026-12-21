"""Windows Player regression. Run on a dedicated test desktop. No input from participants."""
import hashlib
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import time
import zipfile

from test_guided_player import TRIALS, GameWindow, EVIDENCE, csv_rows, player_window, session_matches, wait_for

# SHA-256 over relative names + LF + normalized CSV bytes from run 50201495914.
EXPECTED = '2360a509f3d6d2aaa63530ac729d457b6d7d96af890fd3813605c8a9f5735f0d'

def verify_archive(archive, unity):
    h = hashlib.sha256()
    paths = sorted(unity.glob('*/*/trace_*.csv'), key=lambda p:p.relative_to(unity).as_posix())
    assert len(paths)==210
    for f in paths:
        h.update(f.relative_to(unity).as_posix().encode()+b'\n')
        h.update(f.read_bytes().replace(b'\r\n',b'\n'))
    assert h.hexdigest()==EXPECTED, 'The exported study trajectories changed: '+h.hexdigest()
    print('PASS: 180 primary and 30 filter control traces '+h.hexdigest(), flush=True)
    with zipfile.ZipFile(archive) as z:
        assert z.testzip() is None
        root='DrosophilaNavigationLab/'
        info=json.loads(z.read(root+'build_info.json'))
        assert info['coreVersion']=='0.4.1-workshop' and info['appVersion']=='1.1.1'
        for item in ('MaimonLab_MIT_LICENSE.txt','LICENCIA.md','LEEME.txt','THIRD_PARTY_NOTICES.md',
                     'DrosophilaNavigationLab.exe','UnityPlayer.dll'):
            assert z.getinfo(root+item).file_size>0
        keys={'Managed/NpcLab.Core.dll':'coreAssemblySha256','Managed/NpcLab.Runtime.dll':'runtimeAssemblySha256',
              'StreamingAssets/PEC4.csv':'studyMatrixSha256','StreamingAssets/Drosophila.png':'illustrationSha256'}
        for part,k in keys.items():
            blob=z.read(root+'DrosophilaNavigationLab_Data/'+part)
            assert hashlib.sha256(blob).hexdigest()==info[k],part
    return info

def verify_case(used, case, unity):
    folder, cfg, rows=wait_for(lambda:session_matches(used,None,'replay',case),case+' replay did not save',90)
    assert cfg['datasetRole']=='pec4-replay'
    manifest=json.loads((folder/'session.json').read_bytes())
    assert not manifest['finalResearchEvaluation'] and not manifest['controllerTimingEnabled']
    base=unity/'primary'/case
    recorded=json.loads((base/'configuration.json').read_bytes())
    assert cfg==dict(recorded,datasetRole='pec4-replay')
    for expected in csv_rows(base/'summary.csv'):
        kind=expected['controller']
        assert dict(expected,dataset_role='pec4-replay')==rows[kind],(case,kind,rows[kind])
        tr='trace_'+kind+'.csv'
        assert (folder/tr).read_bytes()==(base/tr).read_bytes(),tr
    if not case.startswith('FC'):
        assert not (folder/'alignment.csv').exists()
        return
    table=wait_for(lambda: csv_rows(folder/'alignment.csv') if (folder/'alignment.csv').is_file() else [], 'missing windows')
    assert len(table)==6 and len({(a['controller'],a['band_deg']) for a in table})==6
    for a in table:
        trace=csv_rows(base/('trace_'+a['controller']+'.csv'))
        active=[r for r in trace if r['after_switch']=='true']
        i=next((j for j in range(len(active)-24) if all(abs(float(x['error_reference_deg']))<float(a['band_deg'])
                for x in active[j:j+25])),None)
        k=a['controller']
        if i is None:
            assert not any(a[f] for f in ['confirmed_s','window_start_s','margin_first_s','margin_own_s'])
        else:
            ts=10+i*.02
            assert abs(float(a['window_start_s'])-ts)<1e-8
            assert abs(float(a['confirmed_s'])-ts-.5)<1e-8
            assert abs(float(a['margin_first_s'])+ts+.5-min(float(r['arrival_s']) for r in rows.values()))<1e-8
            assert abs(float(a['margin_own_s'])+ts+.5-float(rows[k]['arrival_s']))<1e-8
            if a['band_deg']=='15':
                assert abs(ts-10-float(rows[k]['reorientation_s']))<1e-8
    return table

def latency_cells(w):
    # Check the header and each number independently, excluding the margin button.
    frame=w.capture()
    return tuple(frame.crop((*w.local_point(946,y), *w.local_point(1145,y+27))).tobytes()
                 for y in (752,793,833))

def check(archive,unity):
    EVIDENCE.mkdir(parents=True,exist_ok=True)
    info=verify_archive(archive,unity)
    used=set(TRIALS.iterdir()) if TRIALS.is_dir() else set()
    log=EVIDENCE/'Player-PEC4.log'
    with tempfile.TemporaryDirectory(prefix='study game ') as td:
        with zipfile.ZipFile(archive) as z:
            z.extractall(td)
        exe=Path(td)/'DrosophilaNavigationLab/DrosophilaNavigationLab.exe'
        proc=subprocess.Popen([str(exe),'-screen-fullscreen','0','-screen-width','960','-screen-height','600',
            '-force-d3d11','-force-driver-type-warp','-logFile',str(log)],cwd=exe.parent)
        w=None
        try:
            w=GameWindow(wait_for(lambda:player_window(proc.pid),'No Player window'))
            wait_for(lambda:w.primary_visible(448,730),'Menu not ready')
            w.save('GM-menu')
            w.click(1070,666)
            wait_for(lambda:w.primary_visible(100,828),'Instructions did not open')
            w.save('GM-instrucciones')
            w.click(210,829)
            wait_for(lambda:w.primary_visible(448,730),'Back from instructions failed')
            w.click(550,537)
            wait_for(lambda:w.primary_visible(60,674),'Case browser did not open')
            w.save('PEC4-inicio')
            for case,y in [('FC-13',0),('FC-25',610),('FA-27',481),('FB-27',525),('FC-14',567)]:
                if y:
                    w.click(150,555)
                    wait_for(lambda:w.primary_visible(60,668),'Setup did not return')
                    w.click(159,y)
                if case=='FC-14':
                    w.click(272,380)
                if case=='FC-13':
                    w.click(1246,829)
                    wait_for(lambda:w.primary_visible(1202,823),'Prediction was not selected')
                    w.save('GM-pronostico')
                w.click(150,674)
                wait_for(lambda:w.primary_visible(60,577),'Run did not start')
                w.click(130,639)
                table=verify_case(used,case,unity)
                wait_for(lambda:w.primary_visible(60,550),'Results not visible')
                if table:
                    if case=='FC-13':
                        assert w.primary_visible(1203,293), 'Initial selection must be 15 degrees'
                        initial=latency_cells(w)
                        w.save('FC-13-15')
                    w.click(1134,296)
                    wait_for(lambda:w.primary_visible(1100,293),'5 degree band failed')
                    w.save('PEC4-'+case)
                    if case=='FC-13':
                        five=latency_cells(w)
                    w.click(1270,760)
                    w.save('PEC4-'+case+'-propia')
                    w.click(1337,298)
                    wait_for(lambda:w.primary_visible(1307,293),'30 degree band failed')
                    if case=='FC-13':
                        thirty=latency_cells(w)
                        w.save('FC-13-30')
                        assert all(len(set(c))==3 for c in zip(initial,five,thirty)), 'Static latency cell'
                    w.click(1236,296)
                    wait_for(lambda:w.primary_visible(1203,293),'15 degree band failed')
                    if case=='FC-13':
                        assert latency_cells(w)==initial, 'Failed to restore the 15 degree column'
                        print('PASS: FC-13 latency header and both rows change at 5/15/30 degrees and reset',flush=True)
                else:
                    w.save('PEC4-'+case)
                print('PASS: GUI, role, config, trajectories and measurements for '+case,flush=True)
            # First arrival of the repeated case is not yet known when interrupted before the change.
            w.click(170,614)
            wait_for(lambda:w.primary_visible(60,577),'Repeat failed')
            w.click(150,698)
            interrupted,_,rows=wait_for(lambda:session_matches(used,None,'replay','FC-14'),'No interrupted replay')
            assert all(r['state']=='Aborted' and not r['arrival_s'] for r in rows.values())
            partial=wait_for(lambda:csv_rows(interrupted/'alignment.csv') if (interrupted/'alignment.csv').exists() else [], 'Missing partial result')
            assert len(partial)==6 and all(not r['confirmed_s'] and not r['first_arrival_s'] for r in partial)
            wait_for(lambda:w.primary_visible(60,550),'No interrupted screen')
            w.save('GM-interrupcion')
            w.click(164,789)
            wait_for(lambda:w.primary_visible(448,730),'Menu not restored')
            w.save('PEC4-fin')
            w.click(1320,40)
            assert proc.wait(timeout=20)==0
            w=None
            print('PASS: instructions, prediction, interrupted replay, return to menu and normal exit.',flush=True)
        finally:
            if w: w.save('PEC4-fin')
            if proc.poll() is None:
                proc.terminate()
                proc.wait(timeout=20)
    for fault in ['Exception:', 'Could not load file or assembly', 'Serialization layout']:
        assert fault.lower() not in log.read_text(errors='replace').lower(),fault
    print('PASS: '+info['appVersion']+' package, study replay and export',flush=True)

if __name__=='__main__':
    check(Path(sys.argv[1]),Path(sys.argv[2]))
