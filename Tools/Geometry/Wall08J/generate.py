"""Reproduce WALL08J in a scratch directory; never replace retained assets."""
import argparse, os, pathlib, subprocess, sys
HERE=pathlib.Path(__file__).resolve().parent
ROOT=HERE.parents[2]
p=argparse.ArgumentParser();p.add_argument('work');p.add_argument('--source',default=str(ROOT/'Assets/_Project/Editor/Wall08I5PlateauReliefGeometry.txt'));a=p.parse_args()
d=pathlib.Path(a.work).resolve();d.mkdir(parents=True,exist_ok=True)
env=dict(os.environ,WALL07_WORK=str(d))
subprocess.run([sys.executable,str(HERE/'build.py')],env=env,check=True)
code='import runpy; import build; runpy.run_path('+repr(str(HERE.parent/'Wall07'/'finish.py'))+',run_name="__main__")'
subprocess.run([sys.executable,'-c',code],cwd=HERE,env=env,check=True)
subprocess.run([sys.executable,str(HERE/'full.py'),str(d/'final.npz'),str(pathlib.Path(a.source).resolve()),str(d/'Wall08JFullMassifGeometry.txt')],check=True)
