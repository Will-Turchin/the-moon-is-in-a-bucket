"""Encode a 20-second in-engine review with event-driven sound."""
import subprocess as sp,sys
from pathlib import Path
root=Path(__file__).resolve().parents[1]
src=root/'Art/Source'
sys.path.insert(0,str(src/'lib'))
import imageio_ffmpeg as ff, soundfile as sf,numpy as np
exe=ff.get_ffmpeg_exe()
with (src/'events.txt').open('wb') as log:
    render=sp.Popen([root/'Play/ReelCheck.exe'],stdout=sp.PIPE,stderr=log)
    sp.run([exe,'-loglevel','error','-y','-f','rawvideo','-pix_fmt','rgba','-s','1280x800','-r','30','-i','-','-vcodec','libx264','-preset','veryfast','-crf','16','-pix_fmt','yuv420p',src/'film.mp4'],stdin=render.stdout,check=True)
    assert render.wait()==0
snd=root/'Play/Data'
rate=44100
mix=sf.read(snd/'forest.ogg',start=52*rate,frames=rate*20)[0]*.46
for row in (src/'events.txt').read_text().splitlines():
    frame,clip,gain,pitch=row.split()
    data,sr=sf.read(snd/(clip+'.ogg'))
    if data.ndim==2:data=data.mean(1)
    x=np.arange(0,len(data),float(pitch)*sr/rate)
    offset=int(frame)*1470
    n=min(len(x),len(mix)-offset)
    mix[offset:offset+n]+=np.interp(x[:n],np.arange(len(data)),data)[:,None]*float(gain)
mix[:rate//3]*=np.linspace(0,1,rate//3)[:,None]
mix[-rate:]*=np.linspace(1,0,rate)[:,None]
sf.write(src/'mix.wav',mix,rate)
sp.run([exe,'-loglevel','error','-y','-i',src/'film.mp4','-i',src/'mix.wav','-c:v','copy','-c:a','aac','-b:a','192k','-movflags','+faststart',root/'Art/Moonrise.mp4'],check=True)
print(ff.count_frames_and_secs(str(root/'Art/Moonrise.mp4')))
