"""Master the score, ambient loops and layered mono effects for both players."""
from pathlib import Path
import io, sys, uuid, zipfile, subprocess
import numpy as np

src = Path(__file__).resolve().parent / 'Source'
sys.path.insert(0, str(src / 'lib'))
import soundfile as sf
import imageio_ffmpeg

dest = src.parents[1] / 'MoonBucket/Assets/Resources/Grove'
rate = 48000
def samples(t):
    return round(t * rate)

# Name effects on the command line to rebuild only those.
only = sys.argv[1:]
def export(name, a, stream=False):
    if only and name not in only:
        return
    path = dest / (name+'.ogg')
    subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(),'-v','error','-y','-f','f32le',
                    '-ar',str(rate),'-ac',str(a.ndim),'-i','pipe:0','-c:a','libvorbis',
                    '-q:a','5' if stream else '6',path],input=a.astype('<f4').tobytes(),check=True)
    meta = path.with_suffix('.ogg.meta')
    if not meta.exists():
        guid = uuid.uuid5(uuid.NAMESPACE_URL, 'moonbucket/audio/'+name).hex
        meta.write_text(f"""fileFormatVersion: 2
guid: {guid}
AudioImporter:
  externalObjects: {{}}
  serializedVersion: 8
  defaultSettings:
    serializedVersion: 2
    loadType: {2 if stream else 0}
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 1
    quality: 0.85
    conversionMode: 0
    preloadAudioData: {0 if stream else 1}
  platformSettingOverrides: {{}}
  forceToMono: 0
  normalize: 1
  loadInBackground: 0
  ambisonic: 0
  3D: 0
  userData:
  assetBundleName:
  assetBundleVariant:
""")
    out, r = sf.read(path)
    peak = np.max(abs(out))
    assert r == rate and len(out)==len(a) and np.isfinite(out).all() and .01 < peak < .995, name
    print(name, round(len(out)/rate, 3), 'peak', round(peak, 3), 'rms', round(np.mean(out**2)**.5, 4))

# Lengths follow musical phrases. Fold the remaining tail onto the downbeat.
def stream(name, period=None):
    if only and 'score_'+name.lower() not in only:
        return
    a,r = sf.read(src/'Sound'/(name+'.wav'))
    assert r==rate and a.shape[1]==2
    if name.endswith('Air'):
        a *= min(.075 / np.mean(a*a)**.5, .78 / abs(a).max())
    else:
        # Smooth long changes in level without compressing each pluck or drum hit.
        rms = np.sqrt(np.mean(a.reshape(-1, rate*2)**2,axis=1))
        target = .092 / np.maximum(.016, rms)
        envelope = np.convolve(np.pad(target,(3,3),mode='edge'),[.05,.1,.2,.3,.2,.1,.05],'valid')
        a *= np.interp(np.arange(len(a)),(np.arange(len(rms))+.5)*rate,envelope)[:,None]
        a = .81*np.tanh(a/.81)
    if period:
        n = samples(period)
        k = min(samples(1.5),len(a)-n)
        theta = np.linspace(0,np.pi/2,k)[:,None]
        a[:k] = a[n:n+k]*np.cos(theta)+a[:k]*np.sin(theta)
        a = a[:n]
    else:
        a[:480] *= np.linspace(0,1,480)[:,None]
        a[-rate:] *= np.linspace(1,0,rate)[:,None]
    export('score_'+name.lower(),a,True)

for name,period in [('lantern',45),('bramble',40),('quartz',66.2),('knock',122.4),
                    ('thorns',98.17),('stump',56.66),('rise',None),('spill',None),
                    ('groveAir',30),('mineAir',30)]:
    stream(name,period)

sounds = {}
for pack in ['RPGsounds_Kenney','100-CC0-SFX_0','magic']:
    with zipfile.ZipFile(src/(pack+'.zip')) as z:
        for path in z.namelist():
            if path.endswith(('.ogg','.wav')):
                sounds[Path(path).stem] = z.read(path)
for name in ['wicker','wand','crystal','sling']:
    sounds[name]=(src/'Sound'/(name+'.wav')).read_bytes()

def layer(name, gain=1, speed=1, delay=0, start=0, end=None):
    a,r=sf.read(io.BytesIO(sounds[name]),always_2d=True)
    a=a[round(r*start):round(r*end) if end else None].mean(1)
    a=a[np.nonzero(abs(a)>abs(a).max()*.024)[0][0]:]
    x=np.arange(0,len(a),speed*r/rate)
    a=np.interp(x,np.arange(len(a)),a)
    a*=gain/abs(a).max()
    n=min(len(a)//3,720)
    a[-n:]*=np.linspace(1,0,n)
    return np.pad(a,(samples(delay),0))

def cue(name, duration, *layers):
    a=np.zeros(samples(duration))
    for b in layers:
        k=min(len(a),len(b))
        a[:k]+=b[:k]
    n=min(len(a)//3,samples(.14))
    a[-n:]*=np.linspace(1,0,n)
    a[:30]*=np.linspace(0,1,30)
    # Normalize by the busiest 60 ms, with a separate ceiling for sharp attacks.
    blocks=np.array_split(a,max(1,round(duration/.06)))
    loud=max(np.mean(b*b)**.5 for b in blocks)
    a*=min(.83/abs(a).max(),.185/loud)
    export(name,a)

L=layer
for i in range(3):
    step='footstep0'+str([0,4,7][i])
    cue('moss'+str(i),.24,L(step,1,.91),L('cloth'+str(i+1),.44,1.5,.02))
    cue('shale'+str(i),.38,L('footstep0'+str(i+1),1,1.1),L('glass_02',.26,.65,.025),
        L('footstep0'+str(i+1),.18,.96,.093))
cue('journal',.62,L('bookOpen'),L('cloth1',.55,.84,.06))
cue('page',.38,L('bookFlip2'),L('bookPlace2',.42,1.24,.1))
cue('spell',.51,L('wand',.76,.94),L('Misc 02',.62,1.21,.018),L('plop_02',.6,1.37))
cue('sling',.55,L('sling'),L('Wind effects 5',.44,1.47,.014),L('wooden_02',.5,.79))
cue('strike',.27,L('hit_02'),L('plop_01',.66,1.4,.02))
cue('scatter',.55,L('chop',1,.91),L('wicker',.8,1.34,.045,1.3,2),L('cloth1',.5,1.2,.05))
cue('swing',.3,L('knifeSlice2',1,.88))
cue('pick',.36,L('chop',.9,1.17),L('crystal',.68,.57,.018),L('chop',.17,.98,.105))
cue('geode',.98,L('crystal',.64,1.04),L('Ice attack 2',.58,1.1,.04),L('glass_01',.85,.7))
cue('bank',.78,L('handleCoins2'),L('crystal',.6,.8,.028),L('bell_02',.27,1.5,.14))
cue('latch',.34,L('metalLatch'),L('beltHandle1',.56,.96))
cue('widen',.82,L('metalClick'),L('metalLatch',.8,1.14,.12),L('bell_02',.58,1.21,.18))
cue('grab',.42,L('cloth2'),L('plop_01',.58,1.14,.055))
cue('drop',.44,L('dropLeather'),L('plop_02',.6,.82,.029))
cue('protect',3.6,L('Healing Full',.75),L('wand',.52,.68),L('bell_03',.4,.78,.19))
cue('wane',1.4,L('wand',.47,.52),L('glass_02',.69,.72,.09),L('cloth1',.38,.54))
cue('knell',2.85,L('gong_01',.7,.82),L('wicker',1,.65,0,.12,.31),L('wicker',.84,.58,.36,.12,.31))
cue('clear',1.65,L('bell_02',.64),L('wand',.39,1.08,.13))
cue('hoist',.74,L('creak1'),L('metalClick',.45,.86))
cue('pulley',.48,L('creak3',.64,1.24),L('metalLatch',.45,.8,.08))
cue('dock',.68,L('slam_03',1,.82),L('metalLatch',.58,.79,.12))
cue('weave',.66,L('wooden_01'),L('cloth2',.8),L('wooden_03',.68,1.23,.115),L('wicker',.69,1.2,.19,.12,.33))
cue('strain',.32,L('wicker',.72,.78,0,.35,.9),L('creak2',.49,1.38))
cue('breach',.89,L('slam_03',1,.84),L('wicker',1,.9,.035,1.3,2),L('chop',.79,.79,.09))
cue('thud',.43,L('wicker',1,.83,0,.13,.65),L('wooden_02',.78,.67))
cue('splinter',1.72,L('wicker',1,.74,0,1.31,2),L('Fire impact 1',.76,.85),L('metalPot1',.64,.78,.22))
cue('tread',.75,L('slam_03',.9,.61),L('creak2',.64,.58,.03),L('cloth1',.43,.66))
cue('alarm',.85,L('metalPot2',.7,.76),L('wooden_02',.85,.58),L('metalPot2',.53,.69,.24))

# The house. Boards, doors, a purr and a pot, with the fire and music box made from scratch.
def grown(a,gain=1):
    return gain*a/abs(a).max()
rng=np.random.default_rng(4107)
def purr():
    t=np.arange(samples(2.3))/rate
    breath=np.where(t<1.15,np.sin(np.pi*t/1.15),.72*np.sin(np.pi*(t-1.15)/1.15))**.7
    beat=np.maximum(0,np.sin(2*np.pi*np.where(t<1.15,25,22.5)*t))**3
    hum=sum(np.sin(2*np.pi*f*t+f)/k for k,f in enumerate((74,111,148,222,310),1))
    fuzz=np.convolve(rng.normal(size=len(t)),np.ones(60)/60,'same')*6
    return grown((hum+fuzz)*beat*breath,.8)
def crackle():
    a=np.zeros(samples(1.5))
    for at in np.sort(rng.uniform(0,1.3,26)):
        n=samples(rng.uniform(.003,.022));pop=rng.normal(size=n)*np.exp(-np.linspace(0,7,n))*rng.uniform(.12,1)**2
        i=samples(at);a[i:i+n]+=pop[:len(a)-i]
    bed=np.convolve(rng.normal(size=len(a)),np.ones(90)/90,'same')
    return grown(a)+.35*bed*np.sin(np.linspace(0,np.pi,len(a)))
def tine():
    t=np.arange(samples(1.5))/rate
    return grown(sum(g*np.sin(2*np.pi*1046.5*k*t)*np.exp(-t*d) for k,g,d in ((1,1,3.4),(2.0,.22,5),(3.01,.10,8),(5.42,.16,15),(8.9,.05,30))))
cue('purr',2.3,purr())
cue('crackle',1.5,crackle())
cue('chime',1.5,tine(),L('metalClick',.05,1.9))
cue('door',.95,L('doorOpen_1'),L('creak1',.7,.82,.10))
cue('shut',.7,L('doorClose_2'),L('metalLatch',.35,.9,.12))
cue('bubble',1.1,L('plop_01',.8,.8),L('plop_02',.7,1.1,.16),L('splash_01',.4,.8,.05),L('plop_01',.5,1.35,.34),L('plop_02',.5,1.5,.52),L('plop_01',.35,1.1,.7))
for i in range(3):
    cue('board'+str(i),.32,L('footstep0'+str([1,5,8][i]),1,.94),L('wooden_0'+str(i+1),.34,.72,.012))
