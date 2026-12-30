"""Build the album and the two players' streamed score from the ten stereo masters."""
from pathlib import Path
import re
import subprocess
import uuid
import wave
import zipfile

import imageio_ffmpeg
import numpy as np


ART = Path(__file__).resolve().parent
GROVE = ART.parent / 'MoonBucket/Assets/Resources/Grove'
MASTERS = ART / 'Soundtrack'
ALBUM = MASTERS / 'Album'
TITLE = 'The Moon Is in a Bucket'
RATE = 48000
FF = imageio_ffmpeg.get_ffmpeg_exe()
# The repeat point falls in the natural decay after each cadence. Both
# second-wave pieces run to the latest possible arrival of the first Stump.
TRACKS = [
    ('lantern', 'A Thief in the Sky', 73.6),
    ('bramble', 'Wicker and Twine', 43.5),
    ('knock', 'Ride to the Clearing', 120.3),
    ('quartz', 'Beneath the Roots', 85.1),
    ('thorns', 'All the Forest', 96),
    ('tide', 'Two Against the Tide', 96),
    ('stump', 'The Door That Walks', 58.2),
    ('hold', 'Hold the Moon', 57.8),
    ('spill', 'Where the Light Fell', None),
    ('rise', 'The Long Way Home', None),
]


def encode(path, pcm, *options):
    subprocess.run([FF, '-v', 'error', '-y', '-f', 's16le', '-ar', str(RATE), '-ac', '2',
                    '-i', 'pipe:0', *options, path], input=pcm, check=True)
    raw = subprocess.check_output([FF, '-v', 'error', '-xerror', '-i', path,
                                   '-f', 'f32le', '-ac', '2', '-ar', str(RATE), '-'])
    peak = np.max(np.abs(np.frombuffer(raw, '<f4')))
    if len(raw) != len(pcm)*2 or not .01 < peak < .995:
        raise ValueError(f'Check duration and peak for {path} ({len(raw)}, {peak})')


def stream(role, pcm, period):
    name = 'score_night_' + role
    path = GROVE / (name + '.ogg')
    if period:
        frames = np.frombuffer(pcm, '<i2').reshape(-1, 2)
        end = round(period * RATE)
        if end > len(frames):
            raise ValueError(name + ' ends before its repeat point')
        # Carry the last quiet hall reflections over the first attack.
        body = frames[:end].copy()
        tail = frames[end:]
        if len(tail):
            u = np.linspace(0, 1, len(tail))[:, None]
            fade = np.minimum(1, np.arange(len(tail))[:, None] / (RATE*.004))
            body[:len(tail)] = np.rint(body[:len(tail)]*fade + tail*(1-u)**2)
        pcm = body.tobytes()
    encode(path, pcm, '-c:a', 'libvorbis', '-q:a', '6')
    meta = path.with_suffix('.ogg.meta')
    if not meta.exists():
        template = (GROVE / 'score_lantern.ogg.meta').read_text()
        guid = uuid.uuid5(uuid.NAMESPACE_URL, 'moonbucket/audio/' + name).hex
        meta.write_text(re.sub(r'^guid: .*$', 'guid: ' + guid, template, flags=re.M))


def build():
    ALBUM.mkdir(exist_ok=True)
    playlist = ['#EXTM3U']
    full = ALBUM / 'MoonBucket-Soundtrack.wav'
    mp3 = ['-codec:a', 'libmp3lame', '-q:a', '2', '-metadata', 'album=' + TITLE,
           '-metadata', 'genre=Soundtrack', '-metadata', 'comment=Original score made with OpenAI Sound']
    with wave.open(str(full), 'wb') as album:
        album.setparams((2, 2, RATE, 0, 'NONE', ''))
        for number, (role, title, period) in enumerate(TRACKS, 1):
            path = MASTERS / (title.replace(' ', '-') + '.wav')
            with wave.open(str(path)) as source:
                if source.getparams()[:3] != (2, 2, RATE):
                    raise ValueError(f'Expected 48 kHz stereo PCM16 for {path}')
                pcm = source.readframes(source.getnframes())
            album.writeframesraw(pcm)
            stream(role, pcm, period)
            filename = f'{number:02} - {title}.mp3'
            encode(ALBUM / filename, pcm, *mp3, '-metadata', 'title=' + title,
                   '-metadata', f'track={number}/{len(TRACKS)}')
            playlist.extend([f'#EXTINF:{len(pcm)//(4*RATE)},{title}', filename])
            print(filename, len(pcm)/(4*RATE))
    with wave.open(str(full)) as album:
        encode(full.with_suffix('.mp3'), album.readframes(album.getnframes()), *mp3,
               '-metadata', 'title=' + TITLE + ' (Full Score)')
    listing = ALBUM / 'MoonBucket.m3u8'
    listing.write_text('\n'.join(playlist) + '\n', encoding='utf-8')
    with zipfile.ZipFile(ALBUM / 'MoonBucket-Soundtrack.zip', 'w') as bundle:
        for filename in [listing.name, *playlist[2::2]]:
            bundle.write(ALBUM / filename, filename)


if __name__ == '__main__':
    build()
