"""Author low-poly variants in the exact local coordinates of the Unity source meshes.

Input is exported by the Unity editor; no base mesh or material is modified.
The resulting JSON is an intermediate for native Unity Mesh assets and Blender source.
"""
import json, math
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'ArtSource/Tools/base_tools.json'
PALETTES = {
    'Rare': dict(body=(15,3), dark=(15,7), light=(15,0), metal=(43,1), edge=(29,15), gem=(49,0), trim=(19,15)),
    'Premium': dict(body=(13,4), dark=(13,8), light=(13,1), metal=(11,2), edge=(11,0), gem=(49,0), trim=(11,6)),
}

def vec(v): return tuple(v[a] for a in 'xyz')
def sub(a,b): return tuple(x-y for x,y in zip(a,b))
def add(a,b): return tuple(x+y for x,y in zip(a,b))
def mul(a,s): return tuple(x*s for x in a)
def dot(a,b): return sum(x*y for x,y in zip(a,b))
def cross(a,b): return (a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0])
def norm(a): return mul(a,1/max(math.sqrt(dot(a,a)),1e-15))
def uv(pixel): return {'x':(pixel[0]+.5)/64,'y':1-(pixel[1]+.5)/16}
def pixel(value): return (min(63,int(value['x']*64)), min(15,int((1-value['y'])*16)))

class Model:
    def __init__(self, source, tier):
        self.source=source; self.tier=tier; self.p=PALETTES[tier]
        self.scale=1000 if source['name'] in ('axe','pickaxe') else 1
        self.v=[]; self.n=[]; self.uv=[]; self.tri=[]; self.preserved=[]

    def triangle(self, points, color, normals=None):
        n=norm(cross(sub(points[1],points[0]),sub(points[2],points[0])))
        if dot(n,n)<.5: return
        i=len(self.v)
        for j,p in enumerate(points):
            self.v.append(dict(zip('xyz',mul(p,1/self.scale))))
            self.n.append(dict(zip('xyz',normals[j] if normals else n)))
            self.uv.append(uv(color))
        self.tri.extend((i,i+1,i+2))

    def face(self, points, color, outward=None):
        if outward and dot(cross(sub(points[1],points[0]),sub(points[2],points[0])),outward)<0:
            points=list(reversed(points))
        for i in range(1,len(points)-1): self.triangle([points[0],points[i],points[i+1]],color)

    def original(self, predicate, color_fn):
        s=self.source
        for i in range(0,len(s['triangles']),3):
            ids=s['triangles'][i:i+3]; pts=[mul(vec(s['vertices'][j]),self.scale) for j in ids]
            px=pixel(s['uv'][ids[0]])
            if predicate(pts,px,ids):
                self.triangle(pts,color_fn(pts,px),[vec(s['normals'][j]) for j in ids])
                self.preserved.append(i//3)

    def profile(self, levels, center=(0,0), sides=8, colors=None, phase=math.pi/8, cap_bottom=True, cap_top=True):
        # Ring profiles revolve around Unity Y. Radius may be a pair for an ellipse.
        rings=[]
        for y,r in levels:
            rx,rz=r if isinstance(r,tuple) else (r,r)
            rings.append([(center[0]+math.cos(phase+2*math.pi*i/sides)*rx,y,center[1]+math.sin(phase+2*math.pi*i/sides)*rz) for i in range(sides)])
        for j in range(len(rings)-1):
            for i in range(sides):
                k=(i+1)%sides
                a,b,c,d=rings[j][i],rings[j][k],rings[j+1][k],rings[j+1][i]
                color=(colors[j] if colors else self.p['body'])
                # Cross section follows the profile, including inward-facing inner walls.
                self.face([a,d,c,b],color)
        if cap_bottom: self.face(rings[0],self.p['dark'],(0,-1,0))
        if cap_top: self.face(rings[-1],self.p['metal'],(0,1,0))

    def bar(self,a,b,r,color,sides=8):
        axis=norm(sub(b,a)); u=norm(cross(axis,(1,0,0) if abs(axis[0])<.9 else (0,1,0))); v=cross(axis,u)
        rings=[[add(p,add(mul(u,math.cos(i*2*math.pi/sides)*r),mul(v,math.sin(i*2*math.pi/sides)*r))) for i in range(sides)] for p in [a,b]]
        for i in range(sides):
            k=(i+1)%sides
            outward=sub(rings[0][i],a)
            self.face([rings[0][i],rings[0][k],rings[1][k],rings[1][i]],color,outward)
        self.face(rings[0],color,mul(axis,-1));self.face(rings[1],color,axis)

    def prism(self, outline, depth, color, center_x=0, side_color=None):
        # Ear clipping retains concave blade silhouettes. Outline coordinates are (z,y).
        area=sum(outline[i][0]*outline[(i+1)%len(outline)][1]-outline[(i+1)%len(outline)][0]*outline[i][1] for i in range(len(outline)))
        poly=list(outline if area>0 else reversed(outline)); ids=list(range(len(poly)))
        def cr(a,b,c): return (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
        while len(ids)>2:
            for k,b in enumerate(ids):
                a=ids[k-1];c=ids[(k+1)%len(ids)]
                if cr(poly[a],poly[b],poly[c])<=1e-12: continue
                if any(cr(poly[a],poly[b],poly[q])>=0 and cr(poly[b],poly[c],poly[q])>=0 and cr(poly[c],poly[a],poly[q])>=0 for q in ids if q not in [a,b,c]): continue
                for sign in [-1,1]:
                    pts=[(center_x+sign*depth/2,poly[j][1],poly[j][0]) for j in [a,b,c]]
                    self.face(pts,color,(sign,0,0))
                ids.pop(k);break
            else: raise ValueError('Cannot triangulate outline')
        for i,(z,y) in enumerate(poly):
            zz,yy=poly[(i+1)%len(poly)]
            self.face([(center_x-depth/2,y,z),(center_x+depth/2,y,z),(center_x+depth/2,yy,zz),(center_x-depth/2,yy,zz)],side_color or color,(0,-(zz-z),yy-y))

    def badge(self, z,y,size,x, premium=False):
        # Large faceted shield; a single readable accent instead of fine ornament.
        outline=[(z,y+size),(z+size*.65,y),(z,y-size),(z-size*.65,y)]
        self.prism(outline,.014 if self.scale==1 else .045,self.p['metal'],x)
        inner=[(z,y+size*.70),(z+size*.43,y),(z,y-size*.70),(z-size*.43,y)]
        for sign in [-1,1]:
            edge=x+sign*(.009 if self.scale==1 else .026)
            peak=(edge+sign*size*.28,y,z)
            for i,(zz,yy) in enumerate(inner):
                zn,yn=inner[(i+1)%4]
                self.face([(edge,yy,zz),(edge,yn,zn),peak],self.p['gem'] if premium else self.p['light'],(sign,0,0))

    def result(self):
        return dict(name=self.source['name']+'_'+self.tier,tool=self.source['name'],tier=self.tier,
                    vertices=self.v,normals=self.n,uv=self.uv,triangles=self.tri,preservedTriangles=self.preserved)

def bag(m):
    p=m.p; premium=m.tier=='Premium'
    # The complete neck, tie and mouth are copied verbatim, including inner surfaces.
    m.original(lambda pts,px,ids:min(v[1] for v in pts)>.50,
               lambda pts,px:p['metal'] if px==(37,3) else p['body'])
    if premium:
        levels=[(0,.105),(.034,(.174,.19)),(.075,(.22,.232)),(.285,(.218,.236)),(.37,(.165,.178)),(.50843,(.061885,.061885))]
    else:
        levels=[(0,.105),(.034,(.18,.196)),(.11,(.228,.247)),(.295,(.213,.231)),(.37,(.155,.177)),(.50843,(.061885,.061885))]
    # Six-sided top exactly meets the original six-sided neck.
    m.profile(levels,sides=6,phase=math.pi/6,colors=[p['metal'],p['trim'],p['body'],p['body'],p['dark']],cap_top=False)
    m.profile([(.045,(.184,.204)),(.069,(.217,.231)),(.089,(.226,.24))],sides=6,phase=math.pi/6,colors=[p['metal'],p['metal']],cap_bottom=False,cap_top=False)
    for sign in [-1,1]:
        x=sign*.194
        panel=[(-.095,.12),(.095,.12),(.08,.285),(0,.345),(-.08,.285)]
        m.prism(panel,.022,p['dark'],x)
        m.badge(0,.23,.074,x+sign*.015,premium)
    if premium:
        # Four broad corner bindings are visible from either hand/camera side.
        for angle in [math.pi/6,5*math.pi/6,7*math.pi/6,11*math.pi/6]:
            points=[(math.cos(angle)*rx,y,math.sin(angle)*rz) for y,rx,rz in [(.089,.229,.247),(.285,.226,.244),(.365,.177,.194)]]
            for a,b in zip(points,points[1:]):m.bar(a,b,.009,p['metal'],5)

def watering(m):
    p=m.p; premium=m.tier=='Premium'
    # Retain the complete rear grip and original spout, including outlet position.
    m.original(lambda pts,px,ids:all(v[2]<=.16422 for v in pts) or (min(v[2] for v in pts)>.5 and not all(abs(v[1]-.1)<.001 for v in pts) and max(v[2] for v in pts)>.63),
               lambda pts,px:p['metal'] if min(v[2] for v in pts)>.65 else p['dark'])
    center=(0,.395148)
    levels=[(-.25,.20),(-.215,.25),(.13,.25 if premium else .239),(.235,.217),(.25,.217),(.25,.195),(.10,.195)]
    m.profile(levels,center=center,sides=8,colors=[p['metal'],p['body'],p['body'],p['metal'],p['edge'],p['dark']],cap_top=False)
    # Water stays at the original level.
    ring=[(math.cos(i*math.tau/8)*.193,.1,.395148+math.sin(i*math.tau/8)*.193) for i in range(8)]
    m.face(ring,(15,1),(0,1,0))
    m.profile([(-.226,.24),(-.198,.252)],center=center,colors=[p['metal']],cap_bottom=False,cap_top=False)
    for sign in [-1,1]:
        x=sign*(.233 if premium else .224)
        m.prism([(.285,-.15),(.505,-.15),(.535,.075),(.395,.146),(.255,.075)],.016,p['dark'],x)
        m.badge(.395,-.005,.097,x+sign*.012,premium)
    if premium:
        # Tall gold shoulders give the can its own eight-sided silhouette.
        for z in [.245,.545]:
            for sign in [-1,1]:m.bar((sign*.17,-.20,z),(sign*.162,.20,z),.016,p['metal'],5)
    # Faceted rose guard surrounds the existing nozzle without shifting it.
    a=(0,.213,.889);b=(0,.227,.903)
    m.bar(a,b,.093 if premium else .087,p['metal'],8)

def axe(m):
    p=m.p; premium=m.tier=='Premium'
    m.original(lambda pts,px,ids:px==(31,5),lambda pts,px:p['dark'])
    if premium:
        outline=[(-.2407,1.66),(-.2407,2.00),(.30,2.00),(.69,2.1476),(.94,2.04),(.9996,1.70),(.86,1.2174),(.63,1.32),(.57,1.53),(.28,1.47),(.12,1.66)]
        panel=[(.19,1.77),(.35,1.9),(.68,2.02),(.83,1.95),(.87,1.69),(.73,1.43),(.67,1.65),(.33,1.62)]
    else:
        outline=[(-.2407,1.65),(-.2407,1.99),(.23,2.00),(.78,2.1476),(.9996,1.81),(.85,1.2174),(.28,1.43),(.14,1.65)]
        panel=[(.24,1.72),(.31,1.88),(.71,2.02),(.83,1.79),(.73,1.43),(.36,1.57)]
    m.prism(outline,.30,p['metal'],side_color=p['trim'])
    for sign in [-1,1]:
        m.prism(panel,.03,p['body'],sign*.165)
        m.badge(-.025,1.83,.15,sign*.18,premium)
    # Contrasting cutting bevel, not a painted change to the original head.
    edge=([(.69,2.1476),(.94,2.04),(.9996,1.70),(.86,1.2174),(.84,1.51),(.92,1.70),(.865,1.99)] if premium else
          [(.78,2.1476),(.9996,1.81),(.85,1.2174),(.80,1.51),(.91,1.8),(.77,2.04)])
    for sign in [-1,1]:m.prism(edge,.012,p['edge'],sign*.15)
    for a,b,r in [(1.30,1.39,.154),(1.49,1.56,.154),(-.5094,-.43,.148)]:m.bar((-.008,a,-.01),(-.008,b,-.01),r,p['metal'],8)

def pickaxe(m):
    p=m.p; premium=m.tier=='Premium'
    m.original(lambda pts,px,ids:px==(31,3),lambda pts,px:p['dark'])
    if premium:
        outline=[(-1.2311,1.6712),(-.87,1.98),(-.40,2.023),(-.23,1.96),(.23,1.96),(.40,2.023),(.87,1.98),(1.2289,1.6712),(.64,1.80),(.30,1.73),(0,1.67),(-.30,1.73),(-.64,1.80)]
    else:
        outline=[(-1.2311,1.6712),(-.76,1.92),(-.30,1.98),(.30,1.98),(.76,1.92),(1.2289,1.6712),(.66,1.765),(.23,1.74),(-.23,1.74),(-.66,1.765)]
    m.prism(outline,.25,p['metal'],side_color=p['trim'])
    for side in [-1,1]:
        for sign in [-1,1]:
            wing=[(sign*.24,1.90),(sign*.46,1.96),(sign*.80,1.91),(sign*1.01,1.76),(sign*.64,1.835),(sign*.31,1.80)]
            m.prism(wing,.024,p['body'],side*.135)
        m.prism([(-.19,1.68),(.19,1.68),(.20,1.99),(-.20,1.99)],.04,p['dark'],side*.15)
        m.badge(0,1.83,.15,side*.18,premium)
    for a,b in [(1.30,1.38),(1.48,1.55),(-.4881,-.41)]:m.bar((-.006,a,-.016),(-.006,b,-.016),.151,p['metal'])

def scythe(m):
    p=m.p; premium=m.tier=='Premium'
    m.original(lambda pts,px,ids:px==(31,1),lambda pts,px:p['dark'])
    if premium:
        outline=[(-.195,1.11),(-.14,1.243),(.11,1.205),(.35,1.285),(.60,1.23),(.85,1.09),(.97305,.8091),(.73,.965),(.46,1.045),(.23,1.00),(.10,1.085),(-.11,1.06)]
        panel=[(.13,1.15),(.36,1.225),(.58,1.176),(.79,1.06),(.89,.923),(.68,1.023),(.45,1.10),(.25,1.065)]
    else:
        outline=[(-.19,1.09),(-.14,1.243),(.11,1.19),(.34,1.25),(.61,1.195),(.85,1.07),(.97305,.8091),(.72,.95),(.45,1.026),(.12,1.05)]
        panel=[(.14,1.135),(.35,1.193),(.59,1.148),(.79,1.042),(.88,.914),(.68,1.011),(.43,1.086),(.17,1.106)]
    m.prism(outline,.07,p['metal'],side_color=p['trim'])
    for sign in [-1,1]:
        m.prism(panel,.008,p['body'],sign*.039)
        m.badge(-.09,1.14,.075,sign*.052,premium)
    m.bar((0,.928,-.15),(0,1.255,-.15),.06,p['metal'])
    m.bar((0,-.8,0),(0,-.768,0),.040,p['metal'])

def rod(m):
    p=m.p; premium=m.tier=='Premium'
    # The complete shaft and every original line guide remain geometrically identical.
    m.original(lambda pts,px,ids:px==(31,1),lambda pts,px:p['dark'] if max(v[1] for v in pts)<.55 else p['body'])
    center=(0,.2881,-.121)
    m.bar((-.076,center[1],center[2]),(.076,center[1],center[2]),.126 if premium else .116,p['metal'],10 if premium else 8)
    for sign in [-1,1]:
        m.bar((sign*.077,center[1],center[2]),(sign*.09,center[1],center[2]),.089,p['dark'],8)
        m.badge(center[2],center[1],.069,sign*.101,premium)
    # Reel arm follows the original reel envelope.
    m.bar((.105,.288,-.121),(.105,.213,-.16),.014,p['metal'],6)
    m.bar((.095,.213,-.16),(.122,.213,-.16),.023,p['body'],6)
    # Ferrules sit above the hand and below the butt, leaving the grip unobstructed.
    for y,z,r in [(-.265,.003,.035),(1.27,-.002,.032),(1.94,-.095,.028)]:
        m.bar((0,y,z),(0,y+.025,z),r,p['metal'])
    if premium:
        m.profile([(.57,.044),(.65,.067),(.77,.053),(.92,.034)],center=(0,.034),colors=[p['metal'],p['body'],p['metal']])
        crest=[(.066,.65),(.139,.77),(.098,.91),(.062,.83)]
        m.prism(crest,.047,p['metal'])
        for sign in [-1,1]:m.badge(.034,.705,.061,sign*.062,True)
    else:
        m.profile([(.59,.041),(.65,.055),(.77,.046),(.86,.033)],center=(0,.034),colors=[p['metal'],p['body'],p['metal']])
        for sign in [-1,1]:m.badge(.034,.705,.047,sign*.050,False)

BUILDERS={'SeedBag':bag,'WateringCan':watering,'axe':axe,'pickaxe':pickaxe,'FarmScythe':scythe,'FishingRod':rod}

def main():
    sources=json.loads(SOURCE.read_text(encoding='utf-8-sig'))['meshes']
    meshes=[]
    for tier in PALETTES:
        for source in sources:
            m=Model(source,tier);BUILDERS[source['name']](m);meshes.append(m.result())
            print(m.result()['name'],len(m.tri)//3,'triangles;',len(m.preserved),'original triangles preserved')
    (ROOT/'ArtSource/Tools/tool_tiers.json').write_text(json.dumps({'meshes':meshes},separators=(',',':')),encoding='utf-8')

if __name__=='__main__':main()
