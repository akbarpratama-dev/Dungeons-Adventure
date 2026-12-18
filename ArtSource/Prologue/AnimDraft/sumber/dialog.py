"""Kotak dialog dan teks persis seperti di Unity: ukuran, font, kecepatan ketik, dan jeda dari KiDialogueBox/TypewriterText."""
import re,numpy as np,cv2
from PIL import Image,ImageDraw,ImageFont
R='/Users/muhammadakbarpratama/My project/Assets/'
U=2 # 960x540 -> 1920x1080
src=open(R+'Scripts/UI/PrologueCinematic.cs').read()
def shots():
    out=[]; body=src[src.index('Shots = {'):src.index('    };',src.index('Shots = {'))]
    for part in re.split(r'\n        new\(\) \{',body)[1:]:
        im=re.search(r'Image = "(\w+)"',part)[1]; f=lambda k:float((re.search(k+r' = ([\d.]+)f',part) or [0,0])[1])
        pg=[('' if a=='Narrator' else a.strip('"'),b.replace('\\"','"')) for a,b in re.findall(r'\((Narrator|"[^"]+"), "((?:[^"\\]|\\.)*)"\)',part)]
        out.append(dict(image=im,pages=pg,auto='Auto = true' in part,lead=f('Lead'),tail=f('Tail'),seconds=f('Seconds')))
    return out
NAMUN=re.search(r'ReadPage\("([^"]+)"',src)[1]
P=Image.open(R+'Sprites/UI/Forge/KiLintang/panel.png').convert('RGBA'); CI=Image.open(R+'Sprites/UI/Forge/KiLintang/continue.png').convert('RGBA').resize((24*U,18*U),0)
W,H=886*U,164*U
def panel():
    b=20; w,h=P.size; o=Image.new('RGBA',(W,H)); B=b*U
    xs=[(0,b,0,B),(b,w-b,B,W-B),(w-b,w,W-B,W)]; ys=[(0,b,0,B),(b,h-b,B,H-B),(h-b,h,H-B,H)]
    for x0,x1,X0,X1 in xs:
        for y0,y1,Y0,Y1 in ys: o.paste(P.crop((x0,y0,x1,y1)).resize((X1-X0,Y1-Y0),0),(X0,Y0))
    return o
PANEL=panel(); F=ImageFont.truetype(R+'Fonts/Romulus/Romulus.ttf',24*U); FS=ImageFont.truetype(R+'Fonts/Romulus/Romulus.ttf',29*U); COL=(52,31,28,255)
asc,desc=F.getmetrics(); LH=asc+desc
def wrap(t,w):
    L=[];c=''
    for wd in t.split(' '):
        n=(c+' '+wd).strip()
        if F.getlength(n)<=w: c=n
        else: L.append(c);c=wd
    return L+[c]
CPS=24*.75
class Talk:
    """jadwal halaman; hold = waktu baca setelah teks selesai"""
    def __init__(s,pages,auto=True,lead=0.,tail=0.,gap=.0,after=.35):
        s.p=[]; t=lead
        for who,txt in pages:
            at=[];k=t+.12
            for i,c in enumerate(txt):
                at.append(k); k+=1/CPS
                if c in ',;': k+=.08
                elif c in '.?!' and not(i+1<len(txt) and txt[i+1]=='.'): k+=.22
            done=k; end=done+(1.1+.015*len(txt) if auto else .75+.012*len(txt)); s.p.append(dict(who=who,txt=txt,at=np.array(at),t0=t,done=done,end=end,lines=wrap(txt,(886-56)*U))); t=end+gap
        s.t0=lead; s.end=t; s.dur=t+(tail or after)
    def cur(s,t):
        for p in s.p:
            if p['t0']<=t<p['end']: return p
    def viseme(s,who,t):
        """bentuk mulut dari huruf yang sedang diketik"""
        p=s.cur(t)
        if not p or p['who']!=who or t>=p['done']: return 'tutup'
        i=int(np.searchsorted(p['at'],t,side='right'))-1
        if i<0: return 'tutup'
        x=p['txt'].lower(); c=x[i]
        if c in '.,?! -': return 'tutup'
        for j in (i,i+1,i-1):                    # vokal terdekat mendominasi suku kata
            if 0<=j<len(x) and x[j] in 'aeiou': v=x[j]; break
        else: return 'kecil'
        if c in 'mbp': return 'tutup'
        return {'a':'lebar','e':'datar','i':'datar','o':'bulat','u':'bulat'}[v] if c in 'aeiou' else ('kecil' if v!='a' else 'lebar')
    def draw(s,fr,t):
        if not s.p or t<s.t0-.0 or t>s.end+.22: return
        a=min(1,(t-s.t0)/.18) if t<s.end else max(0,1-(t-s.end)/.2)
        if a<=0: return
        p=s.cur(min(t,s.end-.001)); o=PANEL.copy(); d=ImageDraw.Draw(o); n=int(np.searchsorted(p['at'],t,side='right'))
        if p['who']: d.text((28*U,23*U),p['who'],font=FS,fill=COL)
        y=(60 if p['who'] else 32)*U
        for L in p['lines']:
            d.text((28*U,y),L[:max(0,n)],font=F,fill=COL); n-=len(L)+1; y+=LH
        if t>=p['done']+.1:
            bob=int(round(2*np.sin(t*7)))*U; o.alpha_composite(CI,(842*U,H-17*U-18*U-bob))
        q=np.asarray(o)[...,[2,1,0,3]].astype(np.float32); X=(1920-W)//2; Y=1080-16*U-H; al=q[...,3:]/255*a; r=fr[Y:Y+H,X:X+W]; r[:]=(r+(q[...,:3]-r)*al).astype(fr.dtype)
# ------------------------------------------------ gambar mulut tambahan (k garis, d rongga, r lidah, t gigi)
MOUTH={'tutup':["..kkkkkkkk","kk........"],
'kecil':["...kkkkkk.",".kkdddddk.","..kkkkkk.."],
'datar':["..kkkkkkkkk",".kttttttttk",".kddddddddk","..kkkkkkkk."],
'bulat':["...kkkkk..","..kdddddk.","..kddrrdk.","..kdrrrdk.","...kkkkk.."],
'lebar':["....kkkkkkk","..kkttttttk",".kddddddddk",".kddrrrrddk","..kdrrrrdk.","...kkkkkk.."]}
PAL=dict(k=(34,20,52),d=(30,16,66),r=(74,72,196),t=(188,220,246))
def mouth(fr,k,kind,x,y,c,cover,skin,flip=False,pal=PAL):
    """x,y = tengah garis bibir (ruang 1672); c = ukuran sel"""
    if cover:
        a=[int(round(v*k)) for v in cover]; fr[a[1]:a[3],a[0]:a[2]]=skin
    G=MOUTH[kind]; w=max(map(len,G)); z=max(1,int(round(c*k)))
    for j,row in enumerate(G):
        row=row.ljust(w,'.'); row=row[::-1] if flip else row
        for i,ch in enumerate(row):
            if ch=='.': continue
            X=int(round(x*k))+(i-w//2)*z; Y=int(round(y*k))+(j-(1 if len(G)>2 else 0))*z; fr[Y:Y+z,X:X+z]=pal[ch]
if __name__=='__main__':
    S=shots(); tot=0
    for q in S:
        T=Talk(q['pages'],q['auto'],q['lead'],q['tail']); tot+=T.dur; print(q['image'],len(q['pages']),round(T.dur,1))
    print('total',tot,NAMUN)
