"""Print the trailer: render each take in the game, encode, join and add the sound.

python Art/trailer.py                    4K 60 fps master to trailer/trailer.mp4
python Art/trailer.py --draft            720p, a few samples, for review
python Art/trailer.py --check            prove that a frame prints the same in and out of sequence
"""
import argparse,hashlib,re,subprocess as sp,sys,time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import imageio_ffmpeg
root=Path(__file__).resolve().parents[1]
game=root/'Play/MoonBucket.exe'
ff=imageio_ffmpeg.get_ffmpeg_exe()
quiet=[ff,'-hide_banner','-loglevel','error','-y']
def cuts():
    rows=sp.run([game,'--trailer','--cuts'],capture_output=True,text=True,check=True).stdout.split('\n')
    return [(int(a),b.strip()) for a,b in (r.split(' ',1) for r in rows if r.strip())]
def check(folder):
    # The same frames, reached from the cut and reached by playing through the take before.
    marks=cuts();a,b=folder/'alone',folder/'through'
    picks=[marks[i][0] for i in range(1,len(marks)-1,4)]
    def one(args):
        out,frames=args;sp.run([game,'--trailer','--stills',frames,'--size','480x270','--out',out],check=True,stdout=sp.DEVNULL,stderr=sp.DEVNULL)
    with ThreadPoolExecutor(2) as pool:
        list(pool.map(one,[(a,','.join(str(n+3) for n in picks)),(b,','.join(f'{n-1},{n},{n+1},{n+2},{n+3}' for n in picks))]))
    bad=0
    for p in sorted(a.glob('*.png')):
        same=hashlib.md5(p.read_bytes()).digest()==hashlib.md5((b/p.name).read_bytes()).digest()
        bad+=not same;print(p.stem,'same' if same else 'DIFFERENT')
    sys.exit(bool(bad))
def main():
    ap=argparse.ArgumentParser(description=__doc__,formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument('--draft',action='store_true');ap.add_argument('--check',action='store_true')
    ap.add_argument('--size');ap.add_argument('--samples',type=int);ap.add_argument('--jobs',type=int,default=2)
    ap.add_argument('--frames',help='a-b, in frames');ap.add_argument('--out');ap.add_argument('--hevc',action='store_true')
    ap.add_argument('--crf',type=int)
    o=ap.parse_args()
    folder=root/'trailer';folder.mkdir(exist_ok=True)
    if o.check:return check(folder)
    size=o.size or ('1280x720' if o.draft else '3840x2160');samples=o.samples or (4 if o.draft else 16)
    out=Path(o.out) if o.out else folder/('draft.mp4' if o.draft else 'trailer.mp4')
    marks=[n for n,_ in cuts()];first,last=map(int,o.frames.split('-')) if o.frames else (0,marks[-1])
    edges=[first]+[n for n in marks if first<n<last]+[last]
    codec=['-c:v','libx265','-tag:v','hvc1','-x265-params','log-level=error'] if o.hevc else ['-c:v','libx264','-profile:v','high']
    codec+=['-preset','veryfast' if o.draft else 'medium','-crf',str(o.crf or (20 if o.draft else 18)),'-bf','2','-g','60','-pix_fmt','yuv420p',
        '-color_primaries','bt709','-color_trc','bt709','-colorspace','bt709','-color_range','tv']
    def render(span):
        a,b=span;part=folder/f'part{a:04d}.mp4';began=time.time()
        with open(folder/f'part{a:04d}.log','w') as log:
            film=sp.Popen([game,'--trailer','--record','--frames',f'{a}-{b}','--size',size,'--samples',str(samples)],stdout=sp.PIPE,stderr=log)
            code=sp.run(quiet+['-f','rawvideo','-pix_fmt','bgra','-s',size,'-r','60','-i','-','-vf','vflip,scale=out_color_matrix=bt709:out_range=tv,setparams=color_primaries=bt709:color_trc=bt709:colorspace=bt709',*codec,part],stdin=film.stdout).returncode
            film.stdout.close()
            if film.wait() or code:raise SystemExit(f'Frames {a}-{b} failed. See {log.name}')
        print(f'  {a:4d}-{b:4d}  {(time.time()-began)/(b-a)*1000:.0f} ms a frame',flush=True)
        return part
    # Longest first keeps both printers busy to the end.
    spans=sorted(zip(edges,edges[1:]),key=lambda s:s[0]-s[1])
    with ThreadPoolExecutor(o.jobs) as pool:parts=sorted(pool.map(render,spans))
    listing=folder/'parts.txt';listing.write_text(''.join(f"file '{p.as_posix()}'\n" for p in parts))
    sound=root/'Play/Data/trailer.ogg'
    sp.run(quiet+['-f','concat','-safe','0','-i',listing,'-ss',str(first/60),'-t',str((last-first)/60),'-i',sound,'-map','0:v','-map','1:a',
        '-c:v','copy','-c:a','aac','-b:a','320k','-movflags','+faststart',out],check=True)
    probe=sp.run([ff,'-hide_banner','-i',out,'-map','0:v','-c','copy','-f','null','-'],capture_output=True,text=True).stderr
    frames=int(re.findall(r'frame=\s*(\d+)',probe)[-1])
    if frames!=last-first or f', 60 fps' not in probe:raise SystemExit(f'{out} has {frames} frames, not {last-first}, or the wrong rate')
    for p in parts:p.unlink();p.with_suffix('.log').unlink()
    print(f'{out}  {size}  {frames} frames  {out.stat().st_size/1e6:.0f} MB')
main()
