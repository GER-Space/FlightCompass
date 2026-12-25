import sys, numpy as np
from PIL import Image, ImageDraw, ImageFont
S=8  # supersampling
W,H=246,42
def load(path):
    gs=[];labels=[];quads=[];marks=[]
    cur=None
    for line in open(path):
        p=line.split()
        if p[0]=='G': cur=[];gs.append((p[1],cur))
        elif p[0]=='L': labels.append((p[1],float(p[2]),float(p[3])))
        elif p[0]=='M': marks.append((float(p[1]),float(p[2])))
        elif p[0]=='Q': quads.append(tuple(map(float,p[2:]))); gs.append(('lubber',None))
        else: cur.append(tuple(map(float,p)))
    return gs,labels,quads,marks
def draw_tris(img, verts):
    # img float RGBA premult-free "over" compositing, verts list of (x,y,r,g,b,a) in root coords
    for t in range(0,len(verts),3):
        tri=np.array(verts[t:t+3])
        xs=(tri[:,0]+123)*S; ys=(0-tri[:,1])*S   # root y 0 at top, down negative
        col=tri[:,2:6]/255.0
        x0,x1=int(max(0,np.floor(xs.min()))),int(min(img.shape[1]-1,np.ceil(xs.max())))
        y0,y1=int(max(0,np.floor(ys.min()))),int(min(img.shape[0]-1,np.ceil(ys.max())))
        if x1<x0 or y1<y0: continue
        gx,gy=np.meshgrid(np.arange(x0,x1+1)+0.5,np.arange(y0,y1+1)+0.5)
        (ax,bx,cx),(ay,by,cy)=xs,ys
        d=(by-cy)*(ax-cx)+(cx-bx)*(ay-cy)
        if abs(d)<1e-9: continue
        l1=((by-cy)*(gx-cx)+(cx-bx)*(gy-cy))/d
        l2=((cy-ay)*(gx-cx)+(ax-cx)*(gy-cy))/d
        l3=1-l1-l2
        m=(l1>=-1e-6)&(l2>=-1e-6)&(l3>=-1e-6)
        c=l1[...,None]*col[0]+l2[...,None]*col[1]+l3[...,None]*col[2]
        reg=img[y0:y1+1,x0:x1+1]
        a=(c[...,3]*m)[...,None]
        reg[...,:3]=reg[...,:3]*(1-a)+c[...,:3]*a
        reg[...,3:]=reg[...,3:]*(1-a)+a
def render(path):
    gs,labels,quads,marks=load(path)
    img=np.zeros((H*S,W*S,4))
    for name,verts in gs:
        if name=='lubber':
            x,y,w,h=quads[0]; v=[(x,y,255,153,26,255),(x,y+h,255,153,26,255),(x+w,y+h,255,153,26,255),(x,y,255,153,26,255),(x+w,y+h,255,153,26,255),(x+w,y,255,153,26,255)]
            draw_tris(img,v); continue
        draw_tris(img,verts)
        if name=='card':
            # labels (TMP in game; DejaVu here), clipped to the viewport
            lay=Image.new('RGBA',(W*S,H*S)); d=ImageDraw.Draw(lay)
            for t,x,y in labels:
                card=t in 'NESW'
                f=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf'%('-Bold' if card else ''),int((16 if card else 14)*S*0.8))
                d.text(((x+123)*S,(-y)*S),t,font=f,fill=(255,158,36,255) if t=='N' else (242,242,242,255),anchor='mm')
            la=np.asarray(lay).astype(float)/255; mask=np.zeros(la.shape[:2]); mask[7*S:35*S,(123-74)*S:(123+74)*S]=1
            a=(la[...,3]*mask)[...,None]; img[...,:3]=img[...,:3]*(1-a)+la[...,:3]*a; img[...,3:]=img[...,3:]*(1-a)+a
            # waypoint marker: a stand-in for the navball icon (green, 50 %), clipped to the viewport
            lay=Image.new('RGBA',(W*S,H*S)); d=ImageDraw.Draw(lay)
            for x,y in marks:
                cx,cy,r=(x+123)*S,(-y)*S,9*S
                d.polygon([(cx,cy-r),(cx+r*0.75,cy),(cx,cy+r),(cx-r*0.75,cy)],outline=(178,255,102,255),width=int(2.5*S))
                d.ellipse([cx-2.5*S,cy-2.5*S,cx+2.5*S,cy+2.5*S],fill=(178,255,102,255))
            la=np.asarray(lay).astype(float)/255
            a=(la[...,3]*mask*0.5)[...,None]; img[...,:3]=img[...,:3]*(1-a)+la[...,:3]*a; img[...,3:]=img[...,3:]*(1-a)+a
    # side texts
    lay=Image.new('RGBA',(W*S,H*S)); d=ImageDraw.Draw(lay)
    d.text((24*S,21*S),'HDG',font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',int(15*S*0.8)),fill=(0,217,0,255),anchor='mm')
    d.text(((W-24)*S,21*S),'%03d°'%int(sys.argv[2]) if len(sys.argv)>2 else '',font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',int(15*S*0.8)),fill=(242,242,242,255),anchor='mm')
    la=np.asarray(lay).astype(float)/255; a=la[...,3:]; img[...,:3]=img[...,:3]*(1-a)+la[...,:3]*a; img[...,3:]=img[...,3:]*(1-a)+a
    im=Image.fromarray((img*255).clip(0,255).astype(np.uint8),'RGBA').resize((W,H),Image.LANCZOS)
    return im
im=render(sys.argv[1]); im.save(sys.argv[1].replace('.txt','.png'))
