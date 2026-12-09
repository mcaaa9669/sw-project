import wave
from pathlib import Path
import numpy as np
sr=44100
root=Path('ArtPreviews/Audio/CoinPickupCandidates'); root.mkdir(parents=True,exist_ok=True)
x=np.zeros(int(.30*sr))
def pluck(f,d,g,start):
    t=np.arange(int(d*sr))/sr
    # Rounded pluck: steady pitch, fast soft attack, no jump-like upward sweep.
    phase=2*np.pi*f*t
    env=(1-np.exp(-t/.0025))*np.exp(-t/.047)*np.minimum(1,(d-t)/.025)
    a=(np.sin(phase)+.22*np.sin(2*phase)*np.exp(-t/.026)+.045*np.sin(3*phase)*np.exp(-t/.014))*env*g
    k=int(start*sr); n=min(len(a),len(x)-k); x[k:k+n]+=a[:n]
pluck(880,.17,.29,0)
pluck(1320,.22,.34,.048)
# Quiet octave body supplies warmth rather than metallic sparkle.
pluck(660,.15,.055,.048)
x[-int(.025*sr):]*=np.linspace(1,0,int(.025*sr))
p=root/'A3_RoundCoin_Test.wav'
with wave.open(str(p),'wb') as w:
    w.setnchannels(1);w.setsampwidth(2);w.setframerate(sr);w.writeframes(np.round(x*32767).astype('<i2').tobytes())
assert np.isfinite(x).all() and abs(x).max()<.6
with wave.open(str(p),'rb') as w: assert w.getnframes()==len(x)
print(str(p), '0.30 seconds; PCM16 mono 44100 Hz; peak',round(float(abs(x).max()),3))
