# HI=1 python build.py out.blend Part1 Part2 ...   (buduje części z oryginalnego m_hero.py, bez zmian w rzeźbie)
import sys,os,time
import bpy
out=os.path.abspath(sys.argv[1]);names=sys.argv[2:]
D=os.environ.get('SRC','/home/user/w40/w-toku/hero/Art/Blender')
sys.path[:0]=[D,'/home/user/w40/Art/Blender',os.path.join(bpy.utils.resource_path('LOCAL'),'python/lib/python3.13/site-packages')]
sys.argv=['b','-P','m_hero.py','--']
import m_hero as H
for n in names:
    t=time.time()
    if n.startswith('Bazooka'): o=H.bazooka(int(n[7:] or 0))
    else: o=H.PARTS[n]()
    o.location=(0,0,0);print('T',n,round(time.time()-t,1),len(o.data.polygons),flush=True)
bpy.ops.wm.save_as_mainfile(filepath=out)
