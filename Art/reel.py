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
rate=48000
block=rate//30
mix=np.zeros((rate*20,2))
streams={}
for row in (src/'events.txt').read_text().splitlines():
    frame,clip,gain,pitch,pan=row.split()
    offset=int(frame)*block
    if clip.startswith('score_'):
        if float(pitch)>=0:
            data,sr=sf.read(snd/(clip+'.ogg'))
            assert sr==rate
            streams[clip]=(data,round(float(pitch)*rate),0)
        data,cursor,last=streams[clip]
        envelope=np.linspace(last,float(gain),block)[:,None]
        mix[offset:offset+block]+=data[(cursor+np.arange(block))%len(data)]*envelope
        streams[clip]=(data,cursor+block,float(gain))
        if int(pan):del streams[clip]
        continue
    data,sr=sf.read(snd/(clip+'.ogg'))
    if data.ndim==2:data=data.mean(1)
    x=np.arange(0,len(data),float(pitch)*sr/rate)
    n=min(len(x),len(mix)-offset)
    stereo=np.sqrt([1-float(pan),1+float(pan)])
    mix[offset:offset+n]+=np.interp(x[:n],np.arange(len(data)),data)[:,None]*float(gain)*stereo
print('Mix peak',abs(mix).max(),'RMS',np.mean(mix**2)**.5)
mix*=min(1,.94/abs(mix).max())
mix[:rate//3]*=np.linspace(0,1,rate//3)[:,None]
mix[-rate:]*=np.linspace(1,0,rate)[:,None]
sf.write(src/'mix.wav',mix,rate)
sp.run([exe,'-loglevel','error','-y','-i',src/'film.mp4','-i',src/'mix.wav','-c:v','copy','-c:a','aac','-b:a','192k','-movflags','+faststart',root/'Art/Moonrise.mp4'],check=True)
print(ff.count_frames_and_secs(str(root/'Art/Moonrise.mp4')))
