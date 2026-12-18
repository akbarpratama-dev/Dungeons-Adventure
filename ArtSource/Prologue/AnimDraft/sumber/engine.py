import cv2, numpy as np
P='/Users/muhammadakbarpratama/My project/Assets/Resources/Prologue/'
LOOP=6.
def snap(f): return np.sign(f)*max(1,round(abs(f)*LOOP))/LOOP if f else 0.
REF=1672.; OW,OH=1920,1080; FPS=24; STEP=12
rng=np.random.default_rng(7)
_tile=cv2.GaussianBlur(np.tile(rng.random((128,128)).astype(np.float32),(3,3)),(0,0),2.2)[128:256,128:256]
_tile=(_tile-_tile.min())/(_tile.max()-_tile.min())
def noise(x,y):
    """noise halus berulang, x/y dalam satuan ubin"""
    m=cv2.remap(_tile,np.mod(x,128).astype(np.float32),np.mod(y,128).astype(np.float32),cv2.INTER_LINEAR,borderMode=cv2.BORDER_WRAP)
    return m*2-1
def hash01(*a):
    s=np.sin(sum(np.asarray(v,dtype=np.float64)*k for v,k in zip(a,(127.1,311.7,74.7,19.3))))*43758.5453
    return s-np.floor(s)
def ease(k): k=np.clip(k,0,1); return k*k*(3-2*k)
def flick(t,ph,sp=1.):
    w=2*np.pi/LOOP; return .5+.25*np.sin(t*w*round(7*sp)+ph*5)+.15*np.sin(t*w*round(13*sp)+ph*9)+.1*np.sin(t*w*round(23*sp)+ph*3)

class Scene:
    def __init__(s,name,cell=5):
        import glob
        f=[x for x in glob.glob(P+name+'.*') if not x.endswith('.meta')][0]
        im=cv2.imread(f)
        if im.shape[1]>2500: im=cv2.resize(im,(im.shape[1]//2,im.shape[0]//2),interpolation=cv2.INTER_AREA)
        s.im=im; s.h,s.w=im.shape[:2]; s.k=s.w/REF; s.cell=cell
        s.yy,s.xx=np.mgrid[0:s.h,0:s.w].astype(np.float32)
        s.sways=[];s.lights=[];s.parts=[];s.over=[];s.pre=[];s.postl=[];s.sky=None
        s.cam=lambda t:(1.,.5,.5,0.)
    def poly(s,pts,feather=0):
        m=np.zeros((s.h,s.w),np.uint8); cv2.fillPoly(m,[np.round(np.array(pts)*s.k).astype(np.int32)],255)
        if feather:
            f=feather*s.k; m=cv2.GaussianBlur(m,(0,0),f)
        return m.astype(np.float32)/255
    def rect(s,x0,y0,x1,y1): return [(x0,y0),(x1,y0),(x1,y1),(x0,y1)]
    # ---------- gerak lentur
    def sway(s,pts,a,b,amp,f=.5,ph=0.,wave=0.,feather=7,power=1.,fn=None,q=2):
        """bagian di dalam pts bergerak; diam di titik a, penuh di titik b. fn(t) menggantikan sinus."""
        m=s.poly(pts,feather); k=s.k
        if a is None: pr=np.ones_like(m)
        else:
            ax,ay=np.array(a)*k; d=np.array(b)*k-np.array(a)*k; L=(d**2).sum()
            pr=np.clip(((s.xx-ax)*d[0]+(s.yy-ay)*d[1])/L,0,1.2)
        w=m*pr**power; ys,xs=np.where(w>.004)
        if not len(ys): return
        y0,y1,x0,x1=ys.min(),ys.max()+1,xs.min(),xs.max()+1
        s.sways.append(dict(b=(y0,y1,x0,x1),w=w[y0:y1,x0:x1],pr=pr[y0:y1,x0:x1],amp=(amp[0]*k,amp[1]*k),f=snap(f),ph=ph,wave=wave,fn=fn,q=q))
    def breathe(s,pts,top,bottom,amp=4,f=.3,ph=0,feather=10):
        s.sway(pts,bottom,top,(0,-amp),f,ph,0,feather,power=.7,fn=lambda t,f=snap(f),ph=ph:.5-.5*np.cos(2*np.pi*f*t+ph))
    def noisewarp(s,pts,ax,ay,speed,scale=26,feather=4,gate=None):
        m=s.poly(pts,feather)
        if gate is not None: m=m*gate
        ys,xs=np.where(m>.02); y0,y1,x0,x1=ys.min(),ys.max()+1,xs.min(),xs.max()+1
        s.sways.append(dict(b=(y0,y1,x0,x1),w=m[y0:y1,x0:x1],noise=(ax*s.k,ay*s.k,speed,scale*s.k)))
    # ---------- cahaya
    def light(s,x,y,r,amp=.35,col=(60,150,255),ph=None,fn=None):
        s.lights.append((x*s.k/8,y*s.k/8,r*s.k/8,amp,np.array(col,np.float32)/255,len(s.lights)*1.7 if ph is None else ph,fn))
    def build_lights(s):
        h,w=s.h//8+1,s.w//8+1; Y,X=np.mgrid[0:h,0:w].astype(np.float32); s.lg=[]
        for x,y,r,a,c,ph,fn in s.lights:
            g=np.clip(1-np.hypot(X-x,(Y-y))/r,0,1)**1.6
            g=np.round(g*9)/9
            s.lg.append((g[...,None]*c*a,ph,fn))
    # ---------- langit
    def set_sky(s,pts,speed,gate=lambda b,g,r:b>r+15,dark=85,excl=(),warm=48):
        m=s.poly(pts)>.5; L=s.im.mean(2)
        for e in excl: m&=~(s.poly(e)>.5)
        i=s.im.astype(int); m&=(i[...,2]-i[...,0])<warm
        n,lab,st,_=cv2.connectedComponentsWithStats((m&(L>dark)).astype(np.uint8),connectivity=4)
        keep=np.zeros_like(m)
        for i in range(1,n):
            if st[i,4]<25: continue
            px=s.im[lab==i];
            if gate(*[float(v) for v in np.median(px,0)]): keep|=lab==i
        core=cv2.erode(keep.astype(np.uint8),np.ones((7,7),np.uint8)); src=1-core
        _,lb=cv2.distanceTransformWithLabels(src,cv2.DIST_L2,5,labelType=cv2.DIST_LABEL_PIXEL)
        zy,zx=np.where(src==0); order=np.zeros(lb.max()+1,np.int64); order[lb[zy,zx]]=np.arange(len(zy))
        idx=order[lb]; fill=s.im[zy[idx],zx[idx]]
        fill=np.where(core[...,None]>0,s.im,cv2.blur(fill,(15,15)))
        ys=np.where(keep.any(1))[0]; s.sky=(keep,fill,speed*s.k,ys.min(),ys.max()+1)
    # ---------- air
    def water(s,pts,gate,amp=5,sp=1.,spark=.02,sparkcol=(255,240,225),c=None):
        m=(s.poly(pts)>.5)&gate(s.im.astype(int)); c=max(2,int((c or s.cell)*s.k))
        ys,xs=np.where(m); b=(ys.min(),ys.max()+1,xs.min(),xs.max()+1)
        def fn(fr,t,ts):
            y0,y1,x0,x1=b; mm=m[y0:y1,x0:x1]; Y,X=s.yy[y0:y1,x0:x1],s.xx[y0:y1,x0:x1]
            row=np.floor(Y/c)
            d=np.round((np.sin(row*.9+ts*2.6*sp)+.6*np.sin(row*.37-ts*1.7*sp+X*.012))*amp*s.k/c*1.0)*c
            sx=np.clip(X+d,0,s.w-1).astype(int); sy=Y.astype(int)
            ok=mm&m[sy,sx]; sub=fr[y0:y1,x0:x1]; base=fr[sy,sx]
            sub[ok]=base[ok]
            tw=hash01(np.floor(X/(c*2)),np.floor(Y/c),np.floor(ts*5+hash01(np.floor(X/(c*2)),np.floor(Y/c))*5))
            sp_=mm&(tw<spark); sub[sp_]=(sub[sp_]*.35+np.array(sparkcol)*.65)
        s.pre.append(fn)
    def fall(s,quad,sp=150,cols=5,mist=True,bright=(255,248,235),dark=(225,150,90),a=.75):
        """air terjun: quad = kiri-atas, kanan-atas, kanan-bawah, kiri-bawah"""
        m=s.poly(quad)>.5; L=s.im.astype(int); m&=(L[...,0]>L[...,2]+8)|(L.mean(2)>185)
        q=np.array(quad)*s.k; ys,xs=np.where(m); b=(ys.min(),ys.max()+1,xs.min(),xs.max()+1); c=max(2,int(cols*s.k))
        def fn(fr,t,ts):
            y0,y1,x0,x1=b; mm=m[y0:y1,x0:x1]; Y,X=s.yy[y0:y1,x0:x1],s.xx[y0:y1,x0:x1]
            v=np.clip((Y-q[0,1])/(q[3,1]-q[0,1]+1e-3),0,1)
            col=np.floor((X-(q[0,0]+(q[3,0]-q[0,0])*v))/c)
            vv=np.floor((Y-sp*s.k*ts*(1+.35*hash01(col,3.)))/(c*1.)); seg=np.floor(vv/7+hash01(col,9.)*7)
            n=hash01(col,seg); sub=fr[y0:y1,x0:x1].astype(np.float32)
            al=np.where(n>.62,a,0.)[...,None]*mm[...,None]; sub+= (np.array(bright)-sub)*al
            al=np.where(n<.24,a*.55,0.)[...,None]*mm[...,None]; sub+= (np.array(dark)-sub)*al
            fr[y0:y1,x0:x1]=sub
        s.pre.append(fn)
        if mist:
            cx=(q[2,0]+q[3,0])/2/s.k; cy=q[2,1]/s.k; w=abs(q[2,0]-q[3,0])/s.k
            s.spray(cx,cy,w*.9,18,26)
    def spray(s,cx,cy,w,h,n,col=(255,250,240)):
        r=np.random.default_rng(int(cx)); A=r.random((n,4))
        def fn(fr,t,ts):
            for a in A:
                u=(ts*snap(.9+a[0]*.8)+a[1])%1; x=cx+(a[2]-.5)*w*(1+u); y=cy-h*4*u*(1-u)*(.4+a[3])+4
                s.dot(fr,x,y,s.cell*(1.4-u*.6),col,.85*(1-u))
        s.over.append(fn)
    # ---------- partikel
    def dot(s,fr,x,y,size,col,al=1.):
        c=max(1,int(round(s.cell*s.k*.5))); X=int(round(x*s.k/c)*c); Y=int(round(y*s.k/c)*c); z=max(2,int(round(size*s.k)))
        x0,y0,x1,y1=max(X,0),max(Y,0),min(X+z,s.w),min(Y+z,s.h)
        if x1<=x0 or y1<=y0 or al<=.02: return
        r=fr[y0:y1,x0:x1]; r+= (np.array(col,np.float32)-r)*al if fr.dtype==np.float32 else 0
        if fr.dtype!=np.float32: fr[y0:y1,x0:x1]=r*(1-al)+np.array(col)*al
    def particles(s,n,box,vel,col,size=(3,7),life=4.,wob=12,al=.8,seed=1,tw=True,grow=False):
        r=np.random.default_rng(seed); A=r.random((n,7)); x0,y0,x1,y1=box; cols=col if isinstance(col,list) else [col]
        def fn(fr,t,ts):
            for i,a in enumerate(A):
                u=(ts*snap((.7+a[0]*.6)/life)+a[1])%1; q=u*life
                x=x0+a[2]*(x1-x0)+vel[0]*q*(.6+a[5]*.8)+wob*np.sin(q*2+a[3]*6.3); y=y0+a[3]*(y1-y0)+vel[1]*q*(.6+a[4]*.8)
                f=min(1,u*6,(1-u)*4)*(.6+.4*np.sin(ts*2*np.pi*9/LOOP+a[6]*20) if tw else 1)
                z=size[0]+a[4]*(size[1]-size[0]);
                if grow: z*=1+u*1.6
                s.dot(fr,x,y,z,cols[i%len(cols)],al*f)
        s.over.append(fn)
    def smoke(s,x,y,n=7,rise=70,drift=30,size=9,col=(225,215,210),al=.5,life=3.5,seed=3):
        r=np.random.default_rng(seed+int(x)); A=r.random((n*3,3))
        def fn(fr,t,ts):
            for i in range(n):
                u=((ts*snap(1/life))+i/n)%1
                for j in range(3):
                    a=A[i*3+j]; px=x+drift*u**1.4+(a[0]-.5)*size*(1+2*u)+4*np.sin(ts*2*np.pi/LOOP+i); py=y-rise*u+(a[1]-.5)*size
                    s.dot(fr,px,py,size*(.5+u*1.1)*(.6+a[2]*.6),col,al*min(1,u*8)*(1-u))
        s.over.append(fn)
    def birds(s,n,y,speed,x0=-60,spread=90,size=3.5,col=(60,40,40),seed=2,dirn=1,rise=0):
        r=np.random.default_rng(seed); A=r.random((n,4))
        F=[[(-3,-2),(-2,-1),(-1,0),(0,1),(1,0),(2,-1),(3,-2)],[(-3,0),(-2,0),(-1,0),(0,1),(1,0),(2,0),(3,0)],[(-3,2),(-2,1),(-1,0),(0,0),(1,0),(2,1),(3,2)],[(-3,0),(-2,0),(-1,0),(0,1),(1,0),(2,0),(3,0)]]
        def fn(fr,t,ts):
            for i,a in enumerate(A):
                z=size*(.75+.5*a[0]); X=(x0+dirn*(speed*ts*(1+.1*a[3])-i*spread*(.5+.5*a[1]))+300)%3000-300; Y=y+(a[2]-.5)*70-rise*ts+6*np.sin(ts*1.5+i*2)
                g=ts*2.2+a[1]; fl=F[int(ts*9+i*1.7)%4] if (g%1)<.75 else F[1]
                for dx,dy in fl:
                    q=int(round(z*s.k)); px=int(round(X*s.k))+dx*q; py=int(round(Y*s.k))+dy*q
                    if 0<=px<s.w-q and 0<=py<s.h-q: fr[py:py+q,px:px+q]=col
        s.over.append(fn)
    def fog(s,y0,y1,speed,al=.35,col=(150,125,115),scale=90,seed=0,x0=0,x1=1672):
        c=8; h,w=s.h//c+1,s.w//c+1; Y,X=np.mgrid[0:h,0:w].astype(np.float32); yr=Y*c/s.k; xr=X*c/s.k
        env=np.clip((yr-y0)/60,0,1)*np.clip((y1-yr)/60,0,1)*np.clip((xr-x0)/80+.2,0,1)*np.clip((x1-xr)/80+.2,0,1)
        def fn(fr,t,ts):
            n=noise(xr/scale*6+speed*ts/scale*6+seed,yr/scale*13+seed*2)*.6+noise(xr/scale*11+speed*1.7*ts/scale*6,yr/scale*20+9)*.4
            a=np.clip(np.round((n+.25)*5)/5,0,1)*env*al
            A=cv2.resize(a.astype(np.float32),(w*c,h*c),interpolation=cv2.INTER_NEAREST)[:s.h,:s.w,None]
            fr+=(np.array(col,np.float32)-fr)*A
        s.over.append(fn)
    # ---------- wajah
    def blink(s,eyes,skin,times,dur=.16,lash=(24,16,20)):
        """eyes: daftar kotak (x0,y0,x1,y1) di bawah garis bulu mata"""
        def fn(fr,t,ts):
            if any(a<=t%LOOP<a+dur for a in times if a<LOOP-1.1):
                for x0,y0,x1,y1 in eyes:
                    X0,Y0,X1,Y1=[int(round(v*s.k)) for v in (x0,y0,x1,y1)]; fr[Y0:Y1,X0:X1]=skin
                    th=max(3,int(5*s.k)); m=int(Y0+(Y1-Y0)*.62); fr[m:m+th,X0:X1]=lash
        s.pre.append(fn)
    def mouth(s,box,skin,line,on,lip=(50,50,150)):
        """menutup mulut yang di gambar terbuka; on(t)=True berarti tertutup"""
        def fn(fr,t,ts):
            if on(ts):
                X0,Y0,X1,Y1=[int(round(v*s.k)) for v in box]; fr[Y0:Y1,X0:X1]=skin
                x0,y0,x1,y1=[int(round(v*s.k)) for v in line]; fr[y0:y1,x0:x1]=lip
        s.pre.append(fn)
    def openmouth(s,cover,skin,box,on,ink=(28,18,60),tong=(70,62,180)):
        def fn(fr,t,ts):
            if on(ts):
                for b,c in ((cover,skin),(box,ink)):
                    X0,Y0,X1,Y1=[int(round(v*s.k)) for v in b]; fr[Y0:Y1,X0:X1]=c
                x0,y0,x1,y1=box; X0,Y0,X1,Y1=[int(round(v*s.k)) for v in (x0+4,y0+(y1-y0)*.5,x1-4,y1)]; fr[Y0:Y1,X0:X1]=tong
        s.pre.append(fn)
    def cyan(s):
        i=s.im.astype(int); return ((i[...,0]>190)&(i[...,1]>140)&(i[...,2]<150)&(i[...,0]>i[...,2]+90))
    def glowmask(s,mask,sig=3.5):
        c=8; h,w=s.h//c+1,s.w//c+1
        lo=cv2.resize(mask.astype(np.float32),(w,h),interpolation=cv2.INTER_AREA); g=cv2.GaussianBlur(lo,(0,0),sig); return g/max(g.max(),1e-5)
    def addlow(s,fr,g,col,a):
        c=8; G=cv2.resize(np.round(g*10)/10*a,(g.shape[1]*c,g.shape[0]*c),interpolation=cv2.INTER_NEAREST)[:s.h,:s.w,None]
        fr+=np.array(col,np.float32)*G
    # ---------- render
    def frame(s,t):
        ts=np.floor(t*STEP+1e-6)/STEP
        fr=s.im.copy()
        if s.sky:
            keep,fill,v,y0,y1=s.sky; d=int(round(v*t)); sh=cv2.warpAffine(fill[y0:y1],np.float32([[1,0,d],[0,1,0]]),(s.w,y1-y0),flags=cv2.INTER_NEAREST,borderMode=cv2.BORDER_REFLECT)
            k=keep[y0:y1]; fr[y0:y1][k]=sh[k]
        for f in s.pre: f(fr,t,ts)
        if s.sways:
            mx,my=s.xx.copy(),s.yy.copy()
            for q in s.sways:
                y0,y1,x0,x1=q['b']; w=q['w']
                if 'noise' in q:
                    ax,ay,sp,sc=q['noise']; sp2=128*max(1,round(sp*1.3*LOOP/128))/LOOP; sp=128*max(1,round(sp*LOOP/128))/LOOP; X,Y=s.xx[y0:y1,x0:x1]/sc*6,s.yy[y0:y1,x0:x1]/sc*6
                    dx=noise(X,Y+sp*ts)*ax*w*1.6; dy=noise(X+40,Y+sp2*ts)*ay*w*1.6; z=2
                else:
                    v=q['fn'](ts) if q['fn'] else np.sin(2*np.pi*q['f']*ts+q['ph']-q['wave']*q['pr'])
                    if isinstance(v,tuple): dx,dy=v[0]*s.k*w,v[1]*s.k*w
                    else: dx,dy=q['amp'][0]*w*v,q['amp'][1]*w*v
                    z=q['q']
                mx[y0:y1,x0:x1]-=np.round(dx/z)*z; my[y0:y1,x0:x1]-=np.round(dy/z)*z
            fr=cv2.remap(fr,mx,my,cv2.INTER_NEAREST,borderMode=cv2.BORDER_REPLICATE)
        fr=fr.astype(np.float32)
        for f in s.postl: f(fr,t,ts)
        if s.lights:
            L=0
            for g,ph,fn in s.lg: L=L+g*((fn(ts) if fn else max(flick(ts,ph)-.3,-.02)))
            c=8; L=cv2.resize(L,(L.shape[1]*c,L.shape[0]*c),interpolation=cv2.INTER_NEAREST)[:s.h,:s.w]
            fr*=1+L*1.1; fr+=L*38
        for f in s.over: f(fr,t,ts)
        np.clip(fr,0,255,out=fr)
        z,fx,fy,sk=s.cam(t)
        sc=max(OW/s.w,OH/s.h)*z; ox=(s.w*sc-OW)*fx; oy=(s.h*sc-OH)*fy
        if sk:
            n=int(t*30); ox+=(hash01(n,1.)-.5)*2*sk; oy+=(hash01(n,2.)-.5)*2*sk; ox=np.clip(ox,0,max(s.w*sc-OW,0)); oy=np.clip(oy,0,max(s.h*sc-OH,0))
        return cv2.warpAffine(fr.astype(np.uint8),np.float32([[sc,0,-ox],[0,sc,-oy]]),(OW,OH),flags=cv2.INTER_LINEAR if sc<1.5 else cv2.INTER_CUBIC,borderMode=cv2.BORDER_REPLICATE)
def lin(a,b,t,d): return a+(b-a)*ease(t/d)
