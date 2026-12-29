#!/usr/bin/env python3
"""Compile the Ahoy scripts against real Unity 6000.3.28f1 libraries. Usage: ucheck.py [asmdef names...]"""
import json,os,re,sys,glob,subprocess
H=os.path.dirname(os.path.abspath(__file__));D=H+'/unity/opt/unity/Editor/Data';B=D+'/Resources/PackageManager/BuiltInPackages'
PROJ=os.environ.get('AHOY','/home/user/ahoy')+'/Assets';OUT=os.environ.get('UOUT',H+'/out');LIB=H+'/lib';os.makedirs(OUT,exist_ok=True);os.makedirs(LIB,exist_ok=True)
CSC=glob.glob('/usr/lib/dotnet/sdk/*/Roslyn/bincore/csc.dll')[0]
A,G={},{}
for root in[B+'/'+p for p in os.listdir(B)]+[H+'/pkgs/'+p for p in os.listdir(H+'/pkgs')]+[PROJ]:
    for dp,dn,fn in os.walk(root):
        dn[:]=[d for d in dn if not d.endswith('~') and not d.startswith('.')]
        for f in fn:
            if f.endswith('.asmdef'):
                p=dp+'/'+f;j=json.load(open(p,encoding='utf-8-sig'));A[j['name']]=(p,j,root)
                if os.path.exists(p+'.meta'):
                    m=re.search(r'guid: (\w+)',open(p+'.meta').read());G['GUID:'+m[1]]=j['name']
REF=glob.glob(D+'/NetStandard/ref/2.1.0/*.dll')+glob.glob(D+'/NetStandard/compat/2.1.0/shims/*/*.dll')
ENG=[f for f in glob.glob(D+'/Managed/UnityEngine/*.dll')]
RT=[f for f in ENG if not os.path.basename(f).startswith('UnityEditor') or os.path.basename(f)=='UnityEditor.CoreModule.dll'] # scripts may use the editor under #if UNITY_EDITOR
DEF='UNITY_6000 UNITY_6000_3 UNITY_6000_3_28 UNITY_5_3_OR_NEWER UNITY_2017_1_OR_NEWER UNITY_2018_1_OR_NEWER UNITY_2019_1_OR_NEWER UNITY_2019_3_OR_NEWER UNITY_2019_4_OR_NEWER UNITY_2020_1_OR_NEWER UNITY_2020_2_OR_NEWER UNITY_2020_3_OR_NEWER UNITY_2021_1_OR_NEWER UNITY_2021_2_OR_NEWER UNITY_2021_3_OR_NEWER UNITY_2022_1_OR_NEWER UNITY_2022_2_OR_NEWER UNITY_2022_3_OR_NEWER UNITY_2023_1_OR_NEWER UNITY_2023_2_OR_NEWER UNITY_2023_3_OR_NEWER UNITY_6000_0_OR_NEWER UNITY_6000_1_OR_NEWER UNITY_6000_2_OR_NEWER UNITY_6000_3_OR_NEWER UNITY_EDITOR UNITY_EDITOR_64 UNITY_EDITOR_WIN UNITY_STANDALONE UNITY_STANDALONE_WIN UNITY_64 ENABLE_INPUT_SYSTEM NET_STANDARD NET_STANDARD_2_0 NET_STANDARD_2_1 NETSTANDARD NETSTANDARD2_1 CSHARP_7_3_OR_NEWER ENABLE_MONO ENABLE_VR ENABLE_AR ENABLE_UNITY_COLLECTIONS_CHECKS ENABLE_PROFILER ENABLE_BURST_AOT DEBUG TRACE'.split()
SKIP={'Unity.Burst.CodeGen','Unity.InputSystem.ForUI.Editor'}
done={}
def ver(s):return [int(x) for x in re.findall(r'\d+',s)[:3]]
def ok(expr,v):
    v=ver(v);e=expr.strip()
    if not e:return True
    m=re.match(r'^([\[\(])([^,]*),([^\]\)]*)([\]\)])$',e)
    if not m:return v>=ver(e)
    lo,hi=m[2].strip(),m[3].strip();return (not lo or (v>=ver(lo) if m[1]=='[' else v>ver(lo))) and (not hi or (v<=ver(hi) if m[4]==']' else v<ver(hi)))
def pv(n):
    if n=='Unity':return '6000.3.28'
    if n.startswith('com.unity.modules'):return '1.0.0'
    for r in(B,H+'/pkgs'):
        p=f'{r}/{n}/package.json'
        if os.path.exists(p):return json.load(open(p))['version']
def build(n,stack=()):
    if n in done or n in stack:return done.get(n)
    if n not in A:done[n]=None;return None
    p,j,root=A[n];mine=root==PROJ;out=f'{OUT if mine else LIB}/{n}.dll'
    refs=[]
    for r in j.get('references',[])+(['UnityEngine.UI','UnityEditor.UI'] if n=='Unity.InputSystem' else []):
        r=G.get(r,r)
        if r in SKIP:continue
        q=build(r,stack+(n,))
        if q:refs.append(q)
        for x in done.get(r+'#',[]):refs.append(x)
    done[n+'#']=sorted(set(refs)) if not mine else []
    if not mine and os.path.exists(out):done[n]=out;return out
    base=os.path.dirname(p);src=[]
    for dp,dn,fn in os.walk(base):
        if dp!=base and any(f.endswith(('.asmdef','.asmref')) for f in fn):dn[:]=[];continue
        dn[:]=[d for d in dn if not d.endswith('~') and not d.startswith('.')];src+=[dp+'/'+f for f in fn if f.endswith('.cs')]
    if not src:done[n]=None;return None
    defs=list(DEF)
    for v in j.get('versionDefines',[]):
        w=pv(v['name'])
        if w and ok(v['expression'],w):defs.append(v['define'])
    ed=j.get('includePlatforms')==['Editor'] or not mine
    pre=[f for f in glob.glob(root+'/**/*.dll',recursive=True) if not mine and '~' not in f and any(t in f for t in('Burst.Unsafe','System.Runtime','ILSupport'))]
    rsp=f'{OUT}/{n}.rsp';open(rsp,'w').write('\n'.join(['-target:library','-nostdlib','-noconfig','-nologo','-unsafe','-langversion:9.0','-deterministic','-nowarn:0169,0649,0414,0618,0612,0067,0108,0114,1701,1702,0436,0219,0168,0162,3021,8632','-warn:'+('3' if mine else '0'),f'-out:"{out}"','-define:'+';'.join(defs)]+[f'-r:"{r}"' for r in sorted(set(REF+(ENG if ed else RT)+refs+pre))]+[f'"{s}"' for s in src]))
    r=subprocess.run(['dotnet',CSC,'-shared','@'+rsp],capture_output=True,text=True);t=[l.replace(PROJ,'Assets') for l in (r.stdout+r.stderr).splitlines() if l.strip()]
    er=[l for l in t if 'error' in l];print(('OK   ' if not r.returncode else 'FAIL ')+n,f'({len(src)} files, {len(er)} errors, {len(t)-len(er)} warnings)')
    for l in (t[:60] if mine else er[:2]):print('  ',l[-230:])
    done[n]=out if not r.returncode else None;return done[n]
ts=sys.argv[1:] or [n for n in A if A[n][2]==PROJ]
bad=[t for t in ts if not build(t) ];sys.exit(1 if bad else 0)
