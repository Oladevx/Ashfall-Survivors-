#!/usr/bin/env python3
"""Generate source low-poly OBJ meshes for Ashfall. Unity imports these as Resources models."""
from __future__ import annotations
from math import cos, sin, pi
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1] / "Assets/Resources/Ashfall/Models"

class Mesh:
    def __init__(self, name: str):
        self.name = name
        self.vertices: list[tuple[float,float,float]] = []
        self.faces: list[tuple[int,...]] = []
    def face(self, indices): self.faces.append(tuple(i + 1 for i in indices))
    def box(self, c, s):
        x,y,z=c; a,b,d=(v/2 for v in s); base=len(self.vertices)
        self.vertices += [(x-a,y-b,z-d),(x+a,y-b,z-d),(x+a,y+b,z-d),(x-a,y+b,z-d),(x-a,y-b,z+d),(x+a,y-b,z+d),(x+a,y+b,z+d),(x-a,y+b,z+d)]
        for f in [(3,2,1,0),(5,6,7,4),(1,5,4,0),(2,6,5,1),(3,7,6,2),(7,3,0,4)]: self.face([base+i for i in f])
    def sphere(self,c,s,segments=8,rings=5):
        base=len(self.vertices); x,y,z=c; rx,ry,rz=(v/2 for v in s)
        for r in range(rings+1):
            lat=-pi/2 + pi*r/rings
            for a in range(segments):
                ang=2*pi*a/segments
                self.vertices.append((x+rx*cos(lat)*cos(ang),y+ry*sin(lat),z+rz*cos(lat)*sin(ang)))
        for r in range(rings):
            for a in range(segments):
                b=(a+1)%segments; i=base+r*segments+a; j=base+r*segments+b; k=base+(r+1)*segments+b; l=base+(r+1)*segments+a
                if r: self.face((i,j,l))
                if r<rings-1: self.face((j,k,l))
    def rod(self,p1,p2,r1,r2=None,segments=8):
        if r2 is None:r2=r1
        a=tuple(p2[i]-p1[i] for i in range(3)); length=sum(v*v for v in a)**0.5
        if length<1e-6:return
        axis=tuple(v/length for v in a); ref=(0,0,1) if abs(axis[2])<0.85 else (0,1,0)
        u=(axis[1]*ref[2]-axis[2]*ref[1],axis[2]*ref[0]-axis[0]*ref[2],axis[0]*ref[1]-axis[1]*ref[0]); n=sum(v*v for v in u)**0.5; u=tuple(v/n for v in u)
        v=(axis[1]*u[2]-axis[2]*u[1],axis[2]*u[0]-axis[0]*u[2],axis[0]*u[1]-axis[1]*u[0])
        base=len(self.vertices)
        for point,radius in ((p1,r1),(p2,r2)):
            for i in range(segments):
                ang=2*pi*i/segments
                self.vertices.append(tuple(point[k]+radius*(u[k]*cos(ang)+v[k]*sin(ang)) for k in range(3)))
        for i in range(segments):
            j=(i+1)%segments; self.face((base+i,base+j,base+segments+j,base+segments+i))
        self.face(tuple(base+i for i in range(segments-1,-1,-1)))
        self.face(tuple(base+segments+i for i in range(segments)))
    def write(self, color, y_offset=1.0):
        ROOT.mkdir(parents=True,exist_ok=True)
        obj=ROOT/(self.name+'.obj'); mtl=ROOT/(self.name+'.mtl')
        with obj.open('w') as f:
            f.write(f'mtllib {self.name}.mtl\no {self.name}\nusemtl Ashfall_{self.name}\n')
            for x,y,z in self.vertices:f.write(f'v {x:.5f} {y-y_offset:.5f} {z:.5f}\n')
            for face in self.faces:f.write('f '+' '.join(map(str,face))+'\n')
        r,g,b=color
        mtl.write_text(f'newmtl Ashfall_{self.name}\nKa 0.16 0.16 0.16\nKd {r:.3f} {g:.3f} {b:.3f}\nKs 0.16 0.16 0.16\nNs 22\nd 1.0\nillum 2\n',encoding='utf-8')

def person(name, tint, width=1.0, height=1.0, armor=False, cloak=False, horns=False, weapon=False):
    m=Mesh(name); w=width; h=height
    # Low-poly biped with readable head, torso, limbs and silhouette accents.
    m.rod((-0.18*w,0.44*h,0),(0,0.98*h,0),0.12*w,0.24*w,8)
    m.sphere((0,1.18*h,0),(0.32*w,0.38*h,0.3*w),8,5)
    for side in (-1,1):
        m.rod((side*0.13*w,0.45*h,0),(side*0.14*w,0.08*h,0.02),0.095*w,0.07*w,7)
        m.sphere((side*0.14*w,0.08*h,0.07),(0.2*w,0.12*h,0.32*w),7,4)
        m.rod((side*0.18*w,0.87*h,0),(side*0.39*w,0.48*h,0.05),0.075*w,0.06*w,7)
        m.sphere((side*0.39*w,0.48*h,0.05),(0.12*w,0.12*h,0.12*w),6,4)
    if armor:
        m.sphere((-0.26*w,0.88*h,0),(0.28*w,0.22*h,0.34*w),7,4)
        m.sphere((0.26*w,0.88*h,0),(0.28*w,0.22*h,0.34*w),7,4)
        m.box((0,0.7*h,0.17*w),(0.36*w,0.28*h,0.13*w))
    if cloak:
        m.box((0,0.60*h,-0.17*w),(0.56*w,0.72*h,0.12*w))
        m.rod((0,1.34*h,0),(0,1.55*h,0),0.035*w,0.005*w,6)
    if horns:
        for side in (-1,1):m.rod((side*0.1*w,1.29*h,0),(side*0.22*w,1.55*h,-0.02),0.065*w,0.006*w,6)
    if weapon:
        m.rod((0.39*w,0.48*h,0.08),(0.62*w,0.1*h,0.1),0.035*w,0.05*w,7)
        m.rod((0.61*w,0.08*h,0.1),(0.74*w,0.92*h,0.1),0.025*w,0.025*w,6)
    m.write(tint)

person('mara',(0.22,0.48,0.56),width=0.92,height=1.0,cloak=True,weapon=True)
person('bram',(0.48,0.26,0.18),width=1.18,height=1.02,armor=True,weapon=True)
person('ashling',(0.48,0.25,0.20),width=1.0,height=0.88)
person('cinderstalker',(0.72,0.29,0.11),width=0.76,height=1.0,horns=True)
person('slagbound',(0.28,0.30,0.32),width=1.55,height=1.15,armor=True)
person('ashcaller',(0.40,0.24,0.51),width=0.95,height=1.04,weapon=True)
person('hollowmire',(0.20,0.44,0.34),width=1.05,height=1.0,horns=True,weapon=True)
person('cinderelite',(0.78,0.16,0.09),width=1.32,height=1.18,armor=True,horns=True,weapon=True)
person('ashwarden',(0.42,0.12,0.11),width=2.15,height=2.2,armor=True,horns=True,weapon=True)

obelisk=Mesh('broken_obelisk')
obelisk.rod((0,-0.5,0),(0,0.36,0),0.27,0.19,7)
obelisk.rod((0,0.25,0),(0.12,0.49,0.02),0.2,0.04,6)
obelisk.write((0.33,0.30,0.27),y_offset=0)

wall=Mesh('ruined_wall')
for y in (-0.28,0.05,0.36):
    for x in (-0.33,0.0,0.33):
        wall.box((x+(0.16 if int((y+0.3)*10)%2 else -0.10),y,0),(0.39,0.28,0.8))
wall.write((0.28,0.27,0.25),y_offset=0)

rock=Mesh('ash_rock')
rock.sphere((0,0,0),(1.0,0.68,0.84),7,4)
rock.box((0,-0.19,0),(0.82,0.24,0.7))
rock.write((0.31,0.29,0.27),y_offset=0)

marker=Mesh('boundary_marker')
marker.rod((0,-0.5,0),(0,0.38,0),0.32,0.21,6)
marker.rod((0,0.28,0),(0,0.5,0),0.21,0.0,6)
marker.write((0.24,0.22,0.20),y_offset=0)
print(f'Generated 13 low-poly OBJ model sources in {ROOT}')
