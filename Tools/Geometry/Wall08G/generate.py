"""Build WALL08G in scratch; does not overwrite repo assets."""
import argparse, os, pathlib, subprocess, sys
HERE=pathlib.Path(__file__).resolve().parent
p=argparse.ArgumentParser();p.add_argument('work');a=p.parse_args();d=pathlib.Path(a.work).resolve();d.mkdir(parents=True,exist_ok=True)
env=dict(os.environ,WALL07_WORK=str(d))
subprocess.run([sys.executable,str(HERE/'build.py')],env=env,check=True)
code='import runpy; import build; runpy.run_path('+repr(str(HERE.parent/'Wall07'/'finish.py'))+',run_name="__main__")'
subprocess.run([sys.executable,'-c',code],cwd=HERE,env=env,check=True)
subprocess.run([sys.executable,str(HERE/'sculpt.py'),str(d/'final.npz'),str(d/'Wall08GSecondaryReliefGeometry.txt')],check=True)
