"""Rebuild each review variant in scratch. Requires numpy, trimesh, shapely, OpenSCAD."""
import argparse, os, pathlib, runpy, subprocess, sys
HERE=pathlib.Path(__file__).resolve().parent
ROOT=HERE.parents[2]
p=argparse.ArgumentParser();p.add_argument('work');a=p.parse_args();work=pathlib.Path(a.work).resolve()
for mode in 'ABC':
 d=work/mode;d.mkdir(parents=True,exist_ok=True)
 env=dict(os.environ,WALL07_WORK=str(d),WALL08F_MODE=mode,WALL08F_A='.96')
 subprocess.run([sys.executable,str(HERE/'build.py')],env=env,check=True)
 # runpy keeps our build module available to the original finish/export scripts
 for name,args in [('finish',[]),('export',[str(d/'base.txt')])]:
  code='import sys,runpy; import build; sys.argv='+repr([name+'.py']+args)+'; runpy.run_path('+repr(str(HERE.parent/'Wall07'/(name+'.py')))+',run_name="__main__")'
  subprocess.run([sys.executable,'-c',code],cwd=HERE,env=env,check=True)
 subprocess.run([sys.executable,str(HERE.parent/'Wall08E'/'export.py'),str(d/'base.txt'),str(d/'geometry.txt')],check=True)
 data=(d/'geometry.txt').read_text().replace('WALL08E ','WALL08F'+mode+' ',1)
 (d/('Wall08FShoulder'+mode+'Geometry.txt')).write_text(data,encoding='utf-8',newline='\n')
