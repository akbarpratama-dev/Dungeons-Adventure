import sys,subprocess,imageio_ffmpeg,os
from scenes import *
FF=imageio_ffmpeg.get_ffmpeg_exe(); os.makedirs('out',exist_ok=True)
names=['s01','s02','s025','s03A','s03B','s03C','s03D','s04','s05','s06','s07A','s07B','s07C','s07D','s07E','s07F']
fadein={'s01','s025','s03A','s04','s05','s06'}; fadeout={'s02','s025','s03D','s04','s05'}
cv2.setNumThreads(2)
def go(n):
    s=globals()[n](); s.lights and s.build_lights(); N=int(round(s.dur*FPS)); prev=None
    if n=='s02': prev=s01(); prev.build_lights()
    p=subprocess.Popen([FF,'-y','-loglevel','error','-f','rawvideo','-pix_fmt','bgr24','-s',f'{OW}x{OH}','-r',str(FPS),'-i','-','-c:v','libx264','-preset','medium','-crf','19','-pix_fmt','yuv420p','-tune','animation','-threads','2',f'out/{n}.mp4'],stdin=subprocess.PIPE)
    (w,h),_=cv2.getTextSize(s.label,cv2.FONT_HERSHEY_SIMPLEX,.8,2)
    for i in range(N):
        t=i/FPS; f=s.frame(t)
        if prev and t<1: f=cv2.addWeighted(prev.frame(7+t),1-t,f,t,0)
        a=1.
        if n in fadein: a=min(a,ease(t/.5))
        if n in fadeout: a=min(a,ease((s.dur-t)/.5))
        if a<1: f=(f*float(a)).astype(np.uint8)
        x,y=34,OH-34; sub=f[y-h-16:y+12,x-14:x+w+14]; sub[:]=(sub*.35).astype(np.uint8); cv2.putText(f,s.label,(x,y-2),cv2.FONT_HERSHEY_SIMPLEX,.8,(225,235,245),2,cv2.LINE_AA)
        p.stdin.write(f.tobytes())
    p.stdin.close(); p.wait(); print(n,N,flush=True)
if __name__=='__main__':
    from multiprocessing import Pool
    L=sys.argv[1:] or names
    with Pool(3) as P_: P_.map(go,L,chunksize=1)
    open('list.txt','w').write(''.join(f"file 'out/{n}.mp4'\n" for n in names))
    subprocess.check_call([FF,'-y','-loglevel','error','-f','concat','-safe','0','-i','list.txt','-c','copy','draft.mp4']); print('selesai',os.path.getsize('draft.mp4')/1e6,'MB')
