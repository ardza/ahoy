# every compiled program: a sampler named after a texture needs that texture in the same program (Unity on d3d11 insists)
import subprocess,glob,os,sys,re
from concurrent.futures import ThreadPoolExecutor
W=sys.argv[1]; env=dict(os.environ,LD_LIBRARY_PATH=W+'/dxc/lib')
def one(f):
    if open(f,'rb').read(4)!=b'DXBC': return f,None,[]
    t=subprocess.run([W+'/dxc/bin/dxc','-dumpbin',f],capture_output=True,text=True,env=env).stdout
    sam=set(re.findall(r'^;\s*(\w+)\s+sampler\s',t,re.M)); tex=set(re.findall(r'^;\s*(\w+)\s+texture\s',t,re.M))
    return f,(len(sam),len(tex)),[s for s in sam if s.lower().startswith('sampler') and s[7:].lstrip('_') and not re.search('(?i)linear|point|trilinear',s) and s[7:] not in tex and s[8:] not in tex and '_'+s[8:] not in tex]
bad={};n=k=0
with ThreadPoolExecutor(2) as p:
    for f,c,b in p.map(one,sorted(glob.glob(W+'/shc/*.o'))):
        if c is None: continue
        n+=1; k+=c[0]
        for s in b: bad.setdefault((os.path.basename(f).split('_')[0],s),[]).append(os.path.basename(f))
print(n,'programs',k,'samplers'); [print('ORPHAN',a,len(v),v[0]) for a,v in bad.items()]
sys.exit(1 if bad or not n else 0)
