"""Planar differential drive and a perspective RGB camera."""
from math import sin, cos, atan2, hypot, tau
import cv2 as cv
import numpy as np

DT = .1
# x, y, collision radius, height, name, BGR
OBJECTS = [(4, .85, .23, .55, 'pack', (35,105,230)),
           (7, -.62, .36, 3, 'tree', (75,145,45)),
           (11, 2.25, 2, 1.5, 'car', (160,85,40))]
F = 300

class World:
    def __init__(self):
        from ultralytics.utils import ASSETS
        self.person = cv.imread(str(ASSETS/'bus.jpg'))[380:920,35:230]
        self.x, self.y, self.a = 0., .62, 0.
        self.t, self.hidden = 0., False
        self.path = []
        self.clearance = 10.

    def target(self):
        return min(15., 2.4 + .45*self.t)

    def local(self,x,y):
        dx, dy = x-self.x, y-self.y
        return dx*cos(self.a)+dy*sin(self.a), dy*cos(self.a)-dx*sin(self.a)

    def sensor(self):
        return [(*self.local(x,y),r) for x,y,r,*_ in OBJECTS
                if hypot(x-self.x,y-self.y)-r < 3]

    def move(self,v,w):
        left,right = (v-.18*w)/.08,(v+.18*w)/.08
        ds = .04*(right+left)*DT
        da = .08*(right-left)*DT/.36
        self.x += ds*cos(self.a+da/2)
        self.y += ds*sin(self.a+da/2)
        self.a += da
        self.t += DT
        self.path.append((self.x,self.y))
        for x,y,r,*_ in OBJECTS:
            self.clearance = min(self.clearance,hypot(x-self.x,y-self.y)-r-.29)

    def camera(self):
        im = np.full((360,640,3),(240,224,193),np.uint8)
        im[180:] = (162,171,166)
        objects = OBJECTS.copy()
        if not self.hidden:
            objects.append((self.target(),0,.32,1.8,'person',None))
        for d,l,r,h,name,color in sorted([(*self.local(x,y),*rest)
                for x,y,*rest in objects],reverse=True):
            if d < .15: continue
            k = F/d
            u,b = int(320-l*k),int(180+.9*k)
            a,z = int(r*k),int(h*k)
            if u+a<0 or u-a>=640: continue
            if name=='person':
                x0,x1,y0,y1 = max(0,u-a),min(640,u+a),max(0,b-z),min(360,b)
                im[y0:y1,x0:x1] = cv.resize(self.person,(2*a,z))[y0-b+z:y1-b+z,x0-u+a:x1-u+a]
            elif name=='tree':
                cv.rectangle(im,(u-a//3,b-z),(u+a//3,b),(50,75,105),-1)
                cv.circle(im,(u,b-z+2*a),2*a,color,-1)
            else:
                cv.rectangle(im,(u-a,b-z),(u+a,b),color,-1)
                cv.rectangle(im,(u-a//2,b-z*3//4),(u+a//2,b-z//3),(80,65,50),-1)
                if name=='car':
                    for i in (-1,1): cv.circle(im,(u+i*a*2//3,b),max(1,a//6),(35,35,35),-1)
        return im

    def dashboard(self,im,state,v,w):
        panel = np.full((580,960,3),(42,32,22),np.uint8)
        panel[20:380,20:660] = im
        def label(s,x,y,size=.55):
            cv.putText(panel,s,(x,y),0,size,(235,244,237),1,cv.LINE_AA)
        for i,s in enumerate(['GUIDE   /   ROS 2',state,f'Time     {self.t:.1f} s',
                f'Speed    {v:.2f} m/s',f'Yaw      {w:.2f} rad/s',
                f'Gap      {hypot(self.target()-self.x,self.y):.2f} m',
                'H   hide / show','R   restart','Q   exit']):
            label(s,690,55+i*37)
        def p(x,y): return int(48+55*x),int(495-36*y)
        cv.line(panel,p(0,0),p(15,0),(90,90,90),1)
        for x,y,r,h,name,c in OBJECTS:
            u,b=p(x,y)
            if name=='car': cv.rectangle(panel,(u-90,b-24),(u+90,b+24),c,-1)
            else: cv.circle(panel,(u,b),int(40*r),c,-1)
            label(name,u-17,b+6,.45)
        for xy in self.path: cv.circle(panel,p(*xy),1,(180,205,80),-1)
        if not self.hidden: cv.circle(panel,p(self.target(),0),9,(90,240,240),-1)
        def body(x,y):
            return p(self.x+x*cos(self.a)-y*sin(self.a),self.y+x*sin(self.a)+y*cos(self.a))
        cv.fillConvexPoly(panel,np.array([body(x,y) for x,y in
            [(-.2,-.16),(.2,-.16),(.2,.16),(-.2,.16)]]),(220,185,75))
        for y in (-.18,.18): cv.line(panel,body(-.08,y),body(.08,y),(5,5,5),4)
        cv.circle(panel,body(-.15,0),3,(50,50,50),-1)
        cv.circle(panel,body(.18,0),3,(255,255,255),-1)
        return panel

class Pilot:
    def __init__(self):
        self.v = self.w = self.turn = 0.
        self.state = 'READY'

    def command(self,box,scan,yaw):
        if self.state=='ERROR': return 0.,0.
        if box is None:
            self.v = self.w = 0.
            if self.state not in ('STOP','SEARCH'):
                self.state,self.prev,self.turn = 'STOP',yaw,0.
                return 0.,0.
            self.turn += atan2(sin(yaw-self.prev),cos(yaw-self.prev))
            self.prev = yaw
            if self.turn >= tau-1e-6:
                self.state='ERROR'
                return 0.,0.
            self.state='SEARCH'
            return 0.,min(.48,(tau-self.turn)/DT)
        u,height = box
        d = 520/max(height,1)
        angle = atan2(320-u,F)
        goal = angle + .22
        self.state='FOLLOW'
        for x,y,r in sorted(scan):
            if 0 < x < 1.15+r and abs(y)<r+.48:
                side = -1 if y>=0 else 1
                goal = side*max(side*goal,atan2(r+.42-abs(y),max(.4,x)))
                self.state='AVOID'
                break
        self.w += np.clip(2*goal-self.w,-.22,.22)
        self.w = float(np.clip(self.w,-1,1))
        self.v = float(np.clip(.95*(d-1.95),0,.87))
        if any(0<x<.42+r and abs(y)<r+.30 for x,y,r in scan): self.v=0.
        return self.v,self.w


