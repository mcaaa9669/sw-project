import wave, numpy as np
from pathlib import Path
out=Path('ArtPreviews/Audio/CoinPickupCandidates'); sr=44100
with wave.open('Assets/Resources/SHELL_SFX/02_jump.wav','rb') as w:
    src=np.frombuffer(w.readframes(w.getnframes()),dtype='<i2').astype(float)/32768
# Work from the real jump sample; gently low-pass its bright edge.
for _ in range(3): src=np.convolve(src,[.2,.6,.2],mode='same')
N=int(.6*sr)
def sample(rate,gain):
    idx=np.arange(int(len(src)/rate))*rate
    a=np.interp(idx,np.arange(len(src)),src)*gain
    a*=np.minimum(1,np.arange(len(a))/(.004*sr))
    a*=np.minimum(1,np.arange(len(a))[::-1]/(.025*sr))
    return a
def tone(freq,dur,gain,kind=0):
    t=np.arange(int(dur*sr))/sr
    env=(1-np.exp(-t/.0035))*np.exp(-t/(dur/4.2))
    env*=np.minimum(1,(dur-t)/.025)
    phase=2*np.pi*freq*(t+.0009*(1-np.exp(-t/.015)))
    a=np.sin(phase)+.18*np.sin(2*phase)*np.exp(-t/.05)
    if kind: a+=.07*np.sin(3*phase)*np.exp(-t/.035)
    return a*env*gain
def build(name,dur,layers):
    a=np.zeros(int(dur*sr))
    for delay,s in layers:
        k=int(delay*sr); end=min(len(a),k+len(s)); a[k:end]+=s[:end-k]
    # Tiny, quiet tail, with no noisy or metallic layer.
    dry=a.copy()
    for delay,g in [(.038,.065),(.073,.025)]:
        k=int(delay*sr); a[k:]+=dry[:-k]*g
    a*=min(1,.52/max(abs(a).max(),1e-9))
    a[-int(.025*sr):]*=np.linspace(1,0,int(.025*sr))
    with wave.open(str(out/name),'wb') as w:
        w.setnchannels(1);w.setsampwidth(2);w.setframerate(sr);w.writeframes((a*32767).astype('<i2').tobytes())
    print(name, 'duration',dur,'peak',round(float(abs(a).max()),3))
build('A_SoftJumpCoin.wav',.36,[(0,sample(1.65,.42)),(.018,tone(1046.5,.20,.24)),(.09,tone(1568,.21,.19))])
build('B_BubbleCoin.wav',.32,[(0,sample(2.05,.40)),(0,tone(784,.13,.24)),(.065,tone(1318.5,.19,.28))])
build('C_TinySparkleCoin.wav',.43,[(0,sample(1.8,.20)),(0,tone(1046.5,.19,.24,1)),(.055,tone(1318.5,.22,.22,1)),(.11,tone(2093,.24,.14))])
build('D_WarmPluckCoin.wav',.34,[(0,sample(1.5,.30)),(0,tone(659.25,.17,.28,1)),(.065,tone(1318.5,.22,.26,1))])
