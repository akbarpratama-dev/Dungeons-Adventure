import sys,subprocess,os
from scenes import *
import scenes as SC, dialog as D, engine as E
FF=__import__('imageio_ffmpeg').get_ffmpeg_exe(); GF=12; W,H=960,540
still=lambda t:(1.,.5,.5,0.)
def wrapL(s,dur=None,loop=True): s.cam=still; s.dur=dur or (E.LOOP if loop else s.dur); s.loop=loop; return s
SC.S6[:]=[1e9,1.]
def dim(s,base=.70,amp=.10):
    """ruangan remang: terang dasar turun lalu naik-turun mengikuti api"""
    def f(fr,t,ts): w=2*np.pi/E.LOOP; fr*=np.array((base-.05,base-.01,base+.03),np.float32)+amp*(.5*np.sin(ts*w*5)+.3*np.sin(ts*w*11+1)+.2*np.sin(ts*w*19+2))
    s.postl.append(f)
class Say:
    """giliran bicara: (siapa, mulai, selesai, kalimat); bentuk mulut diambil dari hurufnya"""
    def __init__(s,turns):
        s.T=[]
        for who,a,b,txt in turns:
            k=D.Talk([(who,txt)]); p=k.p[0]; at=p['at']; p['at']=a+(at-at[0])/(p['done']-at[0])*(b-a); p['t0']=a; p['done']=b; p['end']=b+.01; s.T.append(k)
    def viseme(s,who,t):
        for k in s.T:
            p=k.p[0]
            if p['who']==who and p['t0']<=t<p['done']: return k.viseme(who,t)
        return 'tutup'
def lips(s,T,who,x,y,c,cover,skin,flip=False,closed=True):
    def fn(fr,t,ts):
        v=T.viseme(who,ts%E.LOOP)
        if v=='tutup' and not closed: return
        D.mouth(fr,s.k,v,x,y,c,cover,skin,flip)
    s.pre.append(fn)
def flames(s,L):
    for x0,y0,x1,y1 in L: s.noisewarp([(x0,y0),(x1,y0),(x1,y1),(x0,y1)],max(3,(x1-x0)*.13),max(4,(y1-y0)*.16),30,max(10,(x1-x0)*.5),max(2,(x1-x0)*.07))
def table(c):
    s=Scene('PRO_03C' if c else 'PRO_03B',6); dim(s)
    for x,y,r in ((170,62,190),(548,58,190),(267,207,130),(175,330,140),(50,40,110)): s.light(x,y,r,.75,WARM)
    s.light(848,790,620,.75,WARM); s.light(1650,310,560,1.0,(35,115,255))
    s.noisewarp([(1600,205),(1672,205),(1672,395),(1600,395)],14,22,40,36,6); flames(s,[(818,748,878,832),(150,40,192,84),(528,38,570,78),(257,190,278,220),(160,312,190,346)])
    s.particles(16,(1560,230,1672,400),(-22,-60),[(60,170,255),(90,220,255)],(4,8),2,14,.95,3)
    s.blink([(792,420 if not c else 418,828,446),(868,412 if not c else 408,892,435)],px(s,845,455),(1.2,4.6)); s.blink([(447,462,496,484)],px(s,470,505),(3.1,)); s.blink([(1270,438,1300,461)],px(s,1325,470),(2.3,))
    ar,la,bi=px(s,470,512),px(s,815,478),px(s,1325,492)
    if c:
        T=Say([('Laras',.2,3.5,'Mereka berhasil bangkit dan membangun negeri'),('Bima',3.9,5.6,'Bagaimana cara mereka melakukannya')])
        lips(s,T,'Laras',846,481,3,(826,464,864,495),la); lips(s,T,'Bima',1296,509,2.6,(1277,497,1310,523),bi,True)
    else:
        T=Say([('Bima',.2,1.8,'Harga makanan naik lagi'),('Arka',2.2,3.8,'Persediaan air menipis'),('Laras',4.2,5.7,'Sangkala tidak akan bertahan')])
        lips(s,T,'Arka',468,533,2.6,(458,526,481,542),ar,closed=False); lips(s,T,'Laras',846,482,3,(828,466,860,494),la,closed=False); lips(s,T,'Bima',1296,511,2.6,(1284,499,1308,523),bi,True,closed=False)
    return wrapL(s)
def g03A():
    s=Scene('PRO_03A',5); dim(s)
    L=[(210,290,300),(322,250,170),(540,258,170),(698,270,160),(730,288,130),(948,277,170),(877,60,190),(1168,55,170),(1557,100,160),(378,512,200),(907,484,160),(575,378,120),(498,790,300),(1637,825,280),(1266,585,260)]
    for x,y,r in L: s.light(x,y,r,.8,WARM)
    s.light(1585,440,560,1.0,(35,115,255)); s.noisewarp([(1500,365),(1660,365),(1660,500),(1500,500)],13,20,42,26,5)
    flames(s,[(180,258,244,330),(312,236,334,266),(529,242,551,274),(688,256,708,284),(722,276,740,300),(937,262,959,292),(864,44,892,78),(1157,40,1179,70),(1547,86,1567,116),(368,498,390,528),(899,472,917,496),(568,364,582,390),(482,762,514,810),(1620,798,1654,846),(1254,566,1280,604)])
    for box,skin,line in (((1353,486,1372,499),(1374,480),(1354,491,1366,494)),((358,675,386,692),(352,692),(362,681,382,684))):
        ph=box[0]; col=px(s,*skin)
        if ph>1000: i=s.im[int(462*s.k):int(486*s.k),int(1350*s.k):int(1376*s.k)].reshape(-1,3).astype(int); q=i[(i[:,2]>225)&(i[:,0]<130)&(i[:,1]>120)]; col=tuple(int(v) for v in np.median(q,0))
        lipc=(46,42,120) if ph>1000 else (70,74,150)
        s.mouth(box,col,line,lambda t,ph=ph:hash01(int((t%E.LOOP)*7),ph*.01)>.5,lipc)
    s.particles(18,(1510,380,1650,500),(-8,-75),[(60,170,255),(90,220,255)],(3,6),1.8,10,.95,3); return wrapL(s)
def g03D():
    s=Scene('PRO_03D',6); dim(s,.74,.11); s.light(165,140,900,1.0,WARM); s.light(165,140,320,.8,WARM)
    for p in ([(66,66),(114,66),(114,200),(66,200)],[(152,66),(228,66),(228,205),(152,205)],[(254,66),(274,66),(274,180),(254,180)]): s.noisewarp(p,7,10,28,34,5)
    return wrapL(s)
def g025(cast=True):
    """seperti di Unity: naik satu per satu, yang lama meredup; latar hitam dengan bara dan percikan api"""
    class S: pass
    s=S(); s.dur=7. if cast else E.LOOP; s.loop=not cast; s.lights=[]; C=6; h,w=OH//C,OW//C; rg=np.random.default_rng(9); N=330; A=rg.random((N,7)); Y,X=np.mgrid[0:h,0:w].astype(np.float32)
    st={'Arka':.4,'Bima':1.8,'Laras':3.2}; xs={'Arka':.5,'Bima':.785,'Laras':.215}; img={}
    for n in st:
        a=cv2.imread(P+f'PRO_025_{n}.png',cv2.IMREAD_UNCHANGED); k=OH*.68/a.shape[0]; img[n]=cv2.resize(a,None,fx=k,fy=k,interpolation=cv2.INTER_NEAREST).astype(np.float32)
    B={n:np.random.default_rng(i+20).random((80,4)) for i,n in enumerate(st)}
    def heat(u): # putih-kuning -> jingga -> merah
        c=np.array([(190,245,255),(70,200,255),(25,120,250),(20,45,190),(10,15,90)],float); p=min(max(u,0),.999)*4; i=int(p); return c[i]*(1-p+i)+c[i+1]*(p-i)
    def frame(t):
        ts=np.floor(t*GF+1e-6)/GF; lo=np.zeros((h,w,3),np.float32); hi=[]
        fl=.5+.3*np.sin(ts*9)+.2*np.sin(ts*23+1)
        n=noise(X*.30,Y*.22+ts*40)*.55+noise(X*.75+30,Y*.55+ts*75)*.45     # lidah api rendah di tepi bawah
        g=np.clip((Y/h-.80)/.20+n*.62-.12,0,1); q=np.floor(g*6)/6; ramp=np.array([(0,0,0),(6,14,60),(8,32,130),(12,75,205),(35,140,250),(90,205,255),(170,240,255)],np.float32); lo+=ramp[np.round(q*6).astype(int)]*.85
        hz=np.clip((Y/h-.35)/.65,0,1)**2*(.6+.4*fl); lo+=(np.floor(hz*12)/12)[...,None]*np.array((2,15,48),np.float32)
        for a in A:   # bara naik
            life=1.6+a[0]*2.6; u=((ts+a[1]*life)/life)%1; x=a[2]*w+np.sin(ts*(1+a[3]*2)+a[4]*9)*(3+a[5]*6)+u*10*(a[6]-.5)*3; y=h*(1.02-u*(.65+a[3]*.55));
            al=(1-u)**.5*(.6+.4*np.sin(ts*14+a[5]*30)**2); hi.append((x,y,u*.85+.02,1 if a[4]<.5 else 2,al,a[3]))
            if a[5]>.55: sp=h*(.65+a[3]*.55)/life; vx=np.cos(ts*(1+a[3]*2)+a[4]*9)*4; [hi.append((x-vx*j*.02,y+sp*j*.022,min(u+.12*j,1),1,al*(.75-.17*j),a[3])) for j in (1,2,3)]   # ekor percikan
        for n_,q in (B.items() if cast else ()):   # semburan saat karakter muncul
            d=ts-st[n_]-.18
            if 0<d<1.3:
                for a in q:
                    an=-np.pi/2+(a[0]-.5)*2.5; v=(55+a[1]*150); x=xs[n_]*w+np.cos(an)*v*d; y=h*.70+np.sin(an)*v*d+95*d*d
                    u=d/(.6+a[2]*.7)
                    if u<1: hi.append((x,y,u,1 if a[3]<.7 else 2,1-u**2,-1.)); hi.append((x-np.cos(an)*1.6,y-np.sin(an)*1.6+.6,min(u+.15,1),1,(1-u)*.6,-1.))
        glow=np.zeros((h,w,3),np.float32); back=np.zeros((h,w,3),np.float32); front=back.copy()
        for x,y,u,z,al,dep in hi:
            x0,y0=int(x),int(y)
            if 0<=x0<w-z and 0<=y0<h-z: c=heat(u)*max(al,0); L=front if (dep<0 or dep>.8) else back; L[y0:y0+z,x0:x0+z]=np.maximum(L[y0:y0+z,x0:x0+z],c); glow[y0:y0+z,x0:x0+z]+=c*.9
        glow=cv2.GaussianBlur(glow,(0,0),2.6)*2.2; up=lambda a:cv2.resize(a,(w*C,h*C),interpolation=cv2.INTER_NEAREST)
        fr=np.zeros((OH,OW,3),np.float32); fr[:h*C,:w*C]=up(np.maximum(lo+glow*.8,back)); cur=[k for k in st if t>=st[k]]
        for n_ in (('Bima','Laras','Arka') if cast else ()):
            u=(t-st[n_])/.7
            if u<=0: continue
            e=1-(1-min(u,1))**3; a=img[n_]; hh,ww=a.shape[:2]; nx=[st[k] for k in st if st[k]>st[n_]]; L=1.
            if nx: L=1-.45*np.clip((t-min(nx))/.7,0,1)
            L=max(L,.55+.45*np.clip((t-4.7)/.4,0,1)) if t>4.7 else L
            y=int(OH*(1-(-.68+.99*e))-hh); x=int(xs[n_]*OW-ww/2); y1=min(y+hh,760)
            if y1<=y: continue
            q=a[:y1-y]; yy=np.arange(y,y1)[:,None]; fade=np.clip((752-yy)/90,0,1); fade=np.floor(fade*9)/9
            warm=np.clip((yy-330)/430,0,1)*(.10+.16*fl); c=q[...,:3]*L; c=c*(1-warm[...,None]*.4)+np.array((20,95,235),np.float32)*(warm[...,None]*L)
            al=(q[...,3]/255*fade)[...,None]; r=fr[y:y1,x:x+ww]; r+=(c-r)*al
        f2=np.zeros_like(fr); f2[:h*C,:w*C]=up(front); m=f2.max(2,keepdims=True)>0; fr=np.where(m,np.maximum(fr*.3,f2),fr)
        return np.clip(fr,0,255).astype(np.uint8)
    s.frame=frame; return s
amb=lambda f:(lambda:wrapL(f()))
def act(f,d=None):
    def g(): s=f(); return wrapL(s,d or s.dur,False)
    return g
G={'01':amb(SC.s01),'02':amb(SC.s02),'02_5':g025,'02_5_latar_api':lambda:g025(False),'03A':g03A,'03B':lambda:table(0),'03C':lambda:table(1),'03D':g03D,'04':amb(SC.s04),'05':amb(SC.s05),'06':amb(SC.s06),'07A':act(SC.s07A),'07B':act(SC.s07B),'07C':act(SC.s07C),'07D':act(SC.s07D),'07E':act(SC.s07E),'07F':act(SC.s07F)}
def frames(s):
    s.lights and s.build_lights(); n=int(round(s.dur*GF)); X=1.
    for i in range(n):
        t=i/GF; f=s.frame(t)
        if s.loop and t>s.dur-X: a=(t-s.dur+X)/X; f=cv2.addWeighted(f,1-a,s.frame(t-s.dur),a,0)
        yield cv2.resize(f,(W,H),interpolation=cv2.INTER_AREA)
def go(k):
    cv2.setNumThreads(2); s=G[k](); o=f'gif/PRO_{k}.gif'
    p=subprocess.Popen([FF,'-y','-loglevel','error','-f','rawvideo','-pix_fmt','bgr24','-s',f'{W}x{H}','-r',str(GF),'-i','-','-filter_complex','split[a][b];[a]palettegen=max_colors=160:stats_mode=full[p];[b][p]paletteuse=dither=none:diff_mode=rectangle','-loop','0',o],stdin=subprocess.PIPE)
    for f in frames(s): p.stdin.write(f.tobytes())
    p.stdin.close(); p.wait(); print(k,s.dur,round(os.path.getsize(o)/1e6,1),'MB',flush=True)
if __name__=='__main__':
    if sys.argv[1]=='test':
        for a in sys.argv[2:]:
            k,ts=a.split(':'); s=G[k](); s.lights and s.build_lights(); F=[cv2.resize(s.frame(float(t)),(960,540),interpolation=cv2.INTER_AREA) for t in ts.split(',')]
            cv2.imwrite(f'u_{k}.png',np.vstack([np.hstack(F[i:i+2]) for i in range(0,len(F),2)]))
    else:
        from multiprocessing import Pool
        with Pool(4) as Q: Q.map(go,list(G) if sys.argv[1]=='all' else sys.argv[1:],chunksize=1)
