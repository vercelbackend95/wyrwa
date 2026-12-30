# compiles passes of a Unity shader to GL programs' text. sh.py shader outname
import re,subprocess,sys,os
D=os.path.dirname(os.path.abspath(__file__)); os.chdir(D)
def go(path,out,passes=(('fwd',0),('line',1))):
    t=open(path).read(); inc=re.search(r'HLSLINCLUDE(.*?)ENDHLSL',t,re.S); inc=inc[1] if inc else ''; ps=re.findall(r'HLSLPROGRAM(.*?)ENDHLSL',t,re.S); os.makedirs('o',exist_ok=True)
    for nm,i in passes:
        if i>=len(ps): continue
        b=ps[i]; v=re.search(r'#pragma vertex (\w+)',b)[1]; f=re.search(r'#pragma fragment (\w+)',b)[1]; s='\n'.join(l for l in (inc+b).splitlines() if '#pragma' not in l); fn=f'o/{out}_{nm}.hlsl'; open(fn,'w').write(s)
        for st,e in (('vert',v),('frag',f)):
            sp=f'o/{out}_{nm}.{st}.spv'; r=subprocess.run(['glslangValidator','-D','-V','--aml','--amb','-I.','-IAssets/Wyrwa/Shaders','-DFAKE','-D_ADDITIONAL_LIGHTS','-S',st,'-e',e,'-o',sp,fn],capture_output=True,text=True)
            if r.returncode: sys.exit('\n'.join(l for l in r.stdout.splitlines() if 'ERROR' in l)[:1500]+f' [{fn} {e}]')
            subprocess.run(['spirv-cross','--version','430','--no-420pack-extension',sp,'--output',sp[:-4]],check=True); open(sp[:-4]+'.json','w').write(subprocess.run(['spirv-cross',sp,'--reflect'],capture_output=True,text=True,check=True).stdout)
if __name__=='__main__': go(sys.argv[1],sys.argv[2])
