"""Paper check of HIGHLINE (east half, the west is its mirror image) in seconds, without Unity: walkable floor per level, islands, props that overlap, markers off the floor.
   $VENV/python Tools/maps/highline/plan.py  -> prints problems, writes .swarm/plan.png (green = main floor, other colours = islands, orange = cover, brown = loose props)
   Reads props and markers from the C# files; walls and rails are typed in below and must follow HighlineLayout.cs."""
import os,re,math,numpy as np
from PIL import Image,ImageDraw
from scipy import ndimage as nd
ROOT=os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..','..')); W=ROOT+'/Assets/Game/Maps/Highline/Editor/'; src=open(W+'HighlineDressing.cs').read(); gp=open(W+'HighlineGameplay.cs').read(); ly=open(W+'HighlineLayout.cs').read()
SZ=dict(PalletCartons=(1.2,1.0),PalletCartonsLow=(1.2,1.0),PalletSacks=(1.2,1.0),PalletDrums=(1.2,1.2),PalletTubs=(1.2,1.0),PalletStack=(1.2,1.0),BeamStack=(3.95,1.22),BigBag=(1.04,1.04),BlockPallet=(1.2,1.0),BoardStack=(2.6,1.34),Skip=(1.32,1.32),WallForm=(2.4,.36),GlassRack=(2.5,1.0),Container20=(6.06,2.44),RebarBundle=(5.7,1.2),SiteToilet=(1.12,1.16),Generator=(1.3,.8),CableReel=(1.3,.8),PowerBox=(.76,.42),ToolChest=(.9,.6),UtilityBox=(.9,.5),AirconUnit=(1,.45),StorageCart=(1.4,.8))
C=0.1; X0,X1,Z0,Z1=-1.0,35.0,-17.0,17.0; nx,nz=int((X1-X0)/C),int((Z1-Z0)/C)
gx,gz=np.meshgrid(X0+(np.arange(nx)+.5)*C,Z0+(np.arange(nz)+.5)*C)
def rect(x0,z0,x1,z1): return (gx>=min(x0,x1))&(gx<=max(x0,x1))&(gz>=min(z0,z1))&(gz<=max(z0,z1))
def rot(x,z,yaw,w,d): a=math.radians(yaw); dx,dz=gx-x,gz-z; u=dx*math.cos(a)-dz*math.sin(a); v=dx*math.sin(a)+dz*math.cos(a); return (abs(u)<=w/2)&(abs(v)<=d/2)
E,P,O,H=13,26.5,34,16; CI,CO,CZ=18.5,24,4.5; SI,SO=16,21.5; HI,HO=26.7,32
floor={0:rect(E,-H,O+.4,H)&~rect(SI,-6.7,SO,-4.9)&~rect(HI+.1,-15.5,HO,-13.7)|rect(-1,-6,8,6)&~rect(1.2,4.3,6.2,5.9)|rect(8,1,E,3.4)|rect(10.6,-5.2,E,-2.2)|rect(-1,-13.6,11,-9.6)|rect(11,-13.6,E,-11.2)|rect(-1,-9.6,1.05,-6)|rect(-1,8.6,5,13.6)|rect(-1,6,1,8.6),
 4:rect(E,2,P+.2,H)&~rect(SI,4.9,SO,6.7)|rect(1.6,10.4,E,12.8)|rect(-1,-13.6,3.8,-9.6), -4:rect(E,-H,P+.2,1)|rect(P+.2,-H,O+.4,-12)|rect(-1,-3,8,6)|rect(8,-2.6,E,-.6)}
ramp={0:[rect(SI-.1,5,SO,6.6),rect(HI,13.8,HO+.1,15.4),rect(SI,-6.6,SO,-5),rect(HI+.1,-15.4,HO,-13.8),rect(3.8,-11.05,9.1,-9.65),rect(1.2,4.4,6.2,5.8)],4:[],-4:[]}
wall={0:[],4:[],-4:[]}
def W_(y,*r): wall[y].append(rect(*r))
for y in (0,-4): 
    if y==0:
        W_(0,CI-.17,-CZ,CI+.17,-3.3); W_(0,CI-.17,-1.4,CI+.17,CZ); W_(0,CO-.17,-CZ,CO+.17,-3.3); W_(0,CO-.17,-1.4,CO+.17,CZ); W_(0,CI,-1.3,CO,CZ); W_(0,CI,-CZ,CO,-CZ+.35)
        for a,b in ((-16,-11),(-9,2.4),(4.2,10),(12,16)): W_(0,P-.1,a,P+.1,b)
        W_(0,23.6,8.6,23.8,12.6); W_(0,O+.2,-H,O+.4,H); W_(0,E,H-.2,O,H); W_(0,E,-H,O,-H+.2)
        for x in (13.7,19.6,25.8):
            for z in (8.6,15.5,-15.5): W_(0,x-.28,z-.28,x+.28,z+.28)
        for r in ((E+.05,3.5,E+.15,15.8),(E+.05,-11,E+.15,-8.2),(E+.05,-15.8,E+.15,-13.7),(8,1,E,1.1),(8,3.3,E,3.4),(10.6,-5.2,E,-5.1),(10.6,-2.3,E,-2.2),(7.9,3.5,8,6),(1.2,-6,4.4,-5.9),(1.2,4.2,6.2,4.3),(1.15,4.25,1.25,5.95),(1.2,5.9,6.2,6),(-1,-13.6,E,-13.5),(11,-11.3,E,-11.2),(10.9,-11.2,11,-9.6),(1,-9.6,1.1,-6),(-1,13.5,5,13.6),(4.9,10.4,5,13.6),(SI,-6.75,SO,-6.65),(SI-.05,-6.7,SI+.05,-4.9),(SI,-4.95,CI-.2,-4.85),(HI+.1,-13.75,HO,-13.65),(3.8,-9.7,9,-9.6),(3.8,-11.1,9,-11),(HI,13.7,HO-.2,13.8)): W_(0,*r)
        W_(0,-.97,-.97,.97,.97)
        for x in (.95,3.8):
            for z in (-13.55,-11.15,-9.65): W_(0,x-.05,z-.05,x+.05,z+.05)
    else:
        W_(-4,CI-.17,-CZ,CO+.17,1); W_(-4,E,.8,P,1.1); W_(-4,E,-H,O,-H+.2); W_(-4,P,-12,P+.2,1); W_(-4,P,-12.2,O,-12); W_(-4,O+.2,-H,O+.4,-12); W_(-4,SI+.05,-6.65,SO,-4.95)
        for x in (13.7,19.6,25.8):
            for z in (-9.6,-15.4): W_(-4,x-.28,z-.28,x+.28,z+.28)
        for r in ((E+.05,-.5,E+.15,.8),(E+.05,-15.7,E+.15,-5),(8,-2.6,E,-2.5),(8,-.7,E,-.6),(7.9,-3,8,-2.6),(7.9,-.6,8,6),(-1,5.9,8,6),(-1,-3,8,-2.9),(-.97,-.97,.97,.97)): W_(-4,*r)
        W_(-4,3.2,4.4,6.2,5.8)
W_(4,CI-.17,2,CO+.17,CZ+.05); W_(4,P,2.1,P+.2,13.6); W_(4,E,15.8,P,16); 
for r in ((E+.05,3.6,E+.15,10.3),(E+.05,12.9,E+.15,15.8),(SI,6.65,SO,6.75),(SI,4.85,SO,4.95),(SI-.05,4.9,SI+.05,6.7),(1.6,10.4,E,10.5),(1.6,12.7,E,12.8),(-1,-13.6,3.8,-13.5),(3.7,-13.6,3.8,-11.1)): W_(4,*r)
for x in (13.7,19.6,25.8):
    for z in (8.6,15.5): W_(4,x-.28,z-.28,x+.28,z+.28)
for z in (10.4,13): W_(4,13.58,z-.12,13.82,z+.12)
num=r'(-?[\d.]+)f?'; items=[]
def lev(y): return {0:0,'Up':4,'Down':-4}.get(y,None) if not re.match(r'-?[\d.]+$',str(y)) else (0 if abs(float(y))<.3 else None)
def ev(e):
    e=e.replace('f','').strip()
    try: return float(eval(e,{}))
    except Exception: return None
def add(n,x,y,z,yaw,kind):
    x=ev(re.sub(r's \*','',x)); z=ev(z); y={'Up':4,'Down':-4}.get(y.strip(),ev(y) if ev(y) is not None else None); yaw=ev(re.sub(r's \*|\* s|R\([^)]*\)|\+','',yaw).strip() or '0') or 0
    if None in (x,z,y): return
    if y not in (0,4,-4): return
    if n.startswith('Container20'): n='Container20'
    if n in SZ: items.append((n,x,int(y),z,yaw,kind))
for m in re.finditer(r'Stack\((s \* [\d.]+f|[-\d.]+f?), (\w+), ([-\d.]+f?), ([^,]+), ((?:"\w+"|s < 0 \? "\w+" : "\w+")[^)]*)\)',src): add(re.findall(r'"(\w+)"',m.group(5))[-1 if '?' in m.group(5) else 0],m.group(1),m.group(2),m.group(3),m.group(4),'cover')
for m in re.finditer(r'k\.Prop\("(\w+)"(?: \+ \([^)]*\))?, V\((s \* [\d.]+f), (\w+), ([-\d.]+f?)\), ([^;]+?)\);',src.split('static void Dress()')[0]): add(m.group(1),m.group(2),m.group(3),m.group(4),m.group(5),'cover')
for x in re.findall(r'foreach \(var x in new\[\] \{ ([\d.f, ]+) \}\) k\.Prop\("WallForm"',src)[0].split(','): add('WallForm',x,'Up','14.0f','0','cover'); items.append(('Skip',float(x.strip('f ')),4,14.9,0,'cover'))
for m in re.finditer(r'Put\("(\w+)", ([\d.f]+), (\w+|[\d.f]+), ([^,]+), ([\d.f]+)',src): add(m.group(1),m.group(2),m.group(3),m.group(4),m.group(5),'loose')
print(len(items),'pieces')
marks=[]
for m in re.finditer(r'\((-?[\d.]+)f?, (0|Up|Down|2\.6f), (-?[\d.]+)f?, (-?[\d.]+)\)',gp): marks.append((float(m.group(1)),{'0':0,'Up':4,'Down':-4}.get(m.group(2)),float(m.group(3)),'cover/any'))
for m in re.finditer(r'\((-?[\d.]+)f?, (0|4f|-4f), (-?[\d.]+)f?\)',gp.split('k.Group("Lanes")')[1].split('k.Group("Sky")')[0]): marks.append((float(m.group(1)),int(m.group(2).strip('f')),float(m.group(3)),'lane'))
for m in re.finditer(r'Both\(MarkerType\.Snipe, ([\d.]+)f, (0|Up|Down), (-?[\d.]+)f',gp): marks.append((float(m.group(1)),{'0':0,'Up':4,'Down':-4}[m.group(2)],float(m.group(3)),'snipe'))
for m in re.finditer(r'new\((3[\d.]+|2[\d.]+)f, (-?[\d.]+)f, \d+\)',ly.split('Spawns =')[1]): marks.append((float(m.group(1)),0,float(m.group(2)),'spawn'))
S=22; sheet=Image.new('RGB',(int((X1-X0)*S)*1,int((Z1-Z0)*S)*3)); 
R=int(round(.42/C)); disk=np.hypot(*np.mgrid[-R:R+1,-R:R+1])<=R+.2
for k,y in enumerate((0,4,-4)):
    solid=np.zeros((nz,nx),bool)
    for w in wall[y]: solid|=w
    ob=np.zeros_like(solid); own=[]
    for n,x,yy,z,yaw,kind in items:
        if yy!=y: continue
        r=rot(x,z,yaw,*SZ[n]); hit=(r&solid).sum()*C*C; o2=(r&ob).sum()*C*C; off=(r&~floor[y]).sum()*C*C
        if hit>.02 or o2>.02 or off>.02: print(f'level {y}: {n} at ({x},{z}) {kind}: overlaps structure {hit:.2f} m2, props {o2:.2f} m2, off the floor {off:.2f} m2')
        if kind=='cover' or (kind=='loose' and hit<=.02 and o2<=.02): ob|=r; own.append((r,kind))
    walk=floor[y].copy()
    for r in ramp[y]: walk|=r
    block=solid|ob; free=walk&~nd.binary_dilation(block,disk)&~nd.binary_dilation(~(walk),disk)
    for r in ramp[y]: pass
    lab,cnt=nd.label(free); sizes=nd.sum(free,lab,range(1,cnt+1))*C*C; big=[i+1 for i in np.argsort(-sizes) if sizes[i]>1.5]
    print(f'level {y}: islands (m2):',[round(float(sizes[i-1]),1) for i in big])
    im=np.zeros((nz,nx,3),np.uint8); im[...]=(20,24,34); im[floor[y]]=(70,74,80); 
    for r in ramp[y]: im[r&walk]=(90,80,50)
    pal=[(60,120,70),(60,90,150),(150,90,60),(130,60,130),(60,140,140),(150,140,60)]
    for j,i in enumerate(big): im[lab==i]=pal[min(j,5)]
    im[solid]=(200,200,200)
    for r,kind in own: im[r]=(230,150,40) if kind=='cover' else (150,110,70)
    p=Image.fromarray(im[::-1]).resize((int((X1-X0)*S),int((Z1-Z0)*S)),Image.NEAREST); d=ImageDraw.Draw(p); T=lambda x,z:((x-X0)*S,(Z1-z)*S)
    for x,yy,z,kind in marks:
        if yy!=y: continue
        ix,iz=int((x-X0)/C),int((z-Z0)/C); ok=0<=ix<nx and 0<=iz<nz and free[iz,ix]; near=False
        if not ok and 0<=ix<nx and 0<=iz<nz: a=free[max(0,iz-12):iz+13,max(0,ix-12):ix+13]; near=a.any()
        c={'spawn':(255,60,60),'lane':(120,255,120),'snipe':(255,120,255)}.get(kind,(255,255,120)); q=T(x,z); d.ellipse((q[0]-4,q[1]-4,q[0]+4,q[1]+4),fill=c if ok else None,outline=c,width=2)
        if not ok: print(f'level {y}: {kind} marker ({x},{z}) not on walkable floor{" (near)" if near else " !!!"}')
    for gxl in range(0,35,5): d.line((*T(gxl,Z0),*T(gxl,Z1)),fill=(50,56,70)); d.text((T(gxl,0)[0]+2,2),str(gxl),fill=(255,255,255))
    for gzl in range(-15,17,5): d.line((*T(X0,gzl),*T(X1,gzl)),fill=(50,56,70)); d.text((2,T(0,gzl)[1]),str(gzl),fill=(255,255,255))
    d.text((40,20),f'LEVEL {y}',fill=(255,255,0)); sheet.paste(p,(0,k*p.height))
os.makedirs(ROOT+'/.swarm',exist_ok=True); sheet.resize((sheet.width//2,sheet.height//2),Image.LANCZOS).save(ROOT+'/.swarm/plan.png')
