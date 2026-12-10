"""Rebuild the shoulder-free CGAL base and all H variants in scratch."""
import argparse,os,pathlib,subprocess,sys
HERE=pathlib.Path(__file__).resolve().parent
p=argparse.ArgumentParser();p.add_argument('work');a=p.parse_args();d=pathlib.Path(a.work).resolve();d.mkdir(parents=True,exist_ok=True)
base=HERE.parent/'Wall08G';env=dict(os.environ,WALL07_WORK=str(d))
subprocess.run([sys.executable,str(base/'build.py')],env=env,check=True)
code='import runpy; import build; runpy.run_path('+repr(str(HERE.parent/'Wall07'/'finish.py'))+',run_name="__main__")'
subprocess.run([sys.executable,'-c',code],cwd=base,env=env,check=True)
for mode in '1234':
 subprocess.run([sys.executable,str(HERE/'edge_relief.py'),str(d/'final.npz'),str(d/f'Wall08H{mode}EdgeReliefGeometry.txt'),mode],check=True)
