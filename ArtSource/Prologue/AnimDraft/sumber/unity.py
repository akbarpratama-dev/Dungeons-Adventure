"""Render animasi prolog untuk Unity: MP4 tanpa dialog, ukuran asli gambar (1 piksel gambar = 1 piksel video).
Yang dipasang di game hanya scene 07: python unity.py 07A 07B 07C 07D 07E 07F
PRO_03B/03C (tidak dipasang) punya jalur tambahan setinggi STRIP di bawah gambar: potongan mulut tiap pembicara dengan cahaya yang sama,
untuk dipilih sesuai huruf yang sedang diketik."""
import gifs as Q
from gifs import *
OUT=E.P+'Anim/'; CELL=64; VIS=('kecil','datar','bulat','lebar')
class Fix:
    v='tutup'
    def viseme(s,who,t): return s.v
def table(c):
    """meja tanpa giliran bicara: bentuk mulut ditentukan dari luar lewat T.v"""
    T=Fix(); old,Q.Say=Q.Say,lambda turns:T
    ol=Q.lips; Q.lips=lambda s,TT,who,*a,**k:None
    s=Q.table(c); Q.lips=ol; Q.Say=old; s.T=T
    ar,la,bi=px(s,470,512),px(s,815,478),px(s,1325,492)
    lips(s,T,'Arka',468,533,2.6,(458,526,481,542),ar,closed=False)
    if c: lips(s,T,'Laras',846,481,3,(826,464,864,495),la); lips(s,T,'Bima',1296,509,2.6,(1277,497,1310,523),bi,True); s.M=[(468,534),(845,482),(1294,510)]
    else: lips(s,T,'Laras',846,482,3,(828,466,860,494),la,closed=False); lips(s,T,'Bima',1296,511,2.6,(1284,499,1308,523),bi,True,closed=False); s.M=[(468,534),(845,482),(1296,511)]
    return s
G['03B']=lambda:table(0); G['03C']=lambda:table(1)
for k,f in (('07C',SC.s07C),('07D',SC.s07D),('07E',SC.s07E)): G[k]=act(f,6.)   # adegan berdialog: jangan membeku sebelum teks selesai
def one(s,t):
    f=s.frame(t)
    if not hasattr(s,'M'): return f
    st=np.zeros((CELL,f.shape[1],3),np.uint8)
    for j,v in enumerate(VIS):
        s.T.v=v; g=s.frame(t)
        for i,(x,y) in enumerate(s.M): X=(i*len(VIS)+j)*CELL; st[:,X:X+CELL]=g[y-32:y+32,x-32:x+32]
    s.T.v='tutup'; return np.vstack([f,st])
def go(k):
    cv2.setNumThreads(2); s=G[k](); fire=k=='02_5_latar_api'
    if not fire:
        E.OW,E.OH=s.w//2*2,s.h//2*2; s.cam=lambda t:(1.,0.,0.,0.); s.lights and s.build_lights()
    n=int(round(s.dur*GF)); p=None; o=OUT+('PRO_025_Api' if fire else 'PRO_'+k)+'.mp4'
    for i in range(n):
        t=i/GF; f=one(s,t)
        if s.loop and t>s.dur-1: a=(t-s.dur+1); f=cv2.addWeighted(f,1-a,one(s,t-s.dur),a,0)
        if fire: f=cv2.resize(f[3::6,3::6],(640,360),interpolation=cv2.INTER_NEAREST)
        if p is None:
            p=subprocess.Popen([FF,'-y','-loglevel','error','-f','rawvideo','-pix_fmt','bgr24','-s',f'{f.shape[1]}x{f.shape[0]}','-r',str(GF),'-i','-','-vf','scale=out_color_matrix=bt709:out_range=tv:flags=accurate_rnd+full_chroma_int,setparams=color_primaries=bt709:color_trc=bt709:colorspace=bt709:range=tv','-c:v','libx264','-profile:v','high','-pix_fmt','yuv420p','-preset','slow','-crf','15','-g',str(GF),'-bf','0','-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709','-movflags','+faststart','-an',o],stdin=subprocess.PIPE)
        p.stdin.write(f.tobytes())
    p.stdin.close(); p.wait(); print(k,s.dur,f.shape,round(os.path.getsize(o)/1e6,1),'MB',flush=True)
if __name__=='__main__':
    os.makedirs(OUT,exist_ok=True); L=[k for k in G if k!='02_5'] if sys.argv[1]=='all' else sys.argv[1:]
    from multiprocessing import Pool
    with Pool(4) as R: R.map(go,L,chunksize=1)
