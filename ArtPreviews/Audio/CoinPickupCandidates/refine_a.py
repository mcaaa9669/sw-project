import wave
import numpy as np
from pathlib import Path
root=Path('ArtPreviews/Audio/CoinPickupCandidates'); sr=44100
with wave.open('Assets/Resources/SHELL_SFX/02_jump.wav','rb') as w:
    raw=np.frombuffer(w.readframes(w.getnframes()),dtype='<i2').astype(float)/32768
src=raw.copy()
for _ in range(6): src=np.convolve(src,[.2,.6,.2],mode='same')
def pitched(rate,gain):
    idx=np.arange(int(len(src)/rate))*rate
    x=np.interp(idx,np.arange(len(src)),src)
    t=np.arange(len(x))/sr
    x*=np.minimum(1,t/.004)*np.minimum(1,(len(x)/sr-t)/.03)
    return x*gain
x=np.zeros(int(.39*sr))
def add(a,start):
    k=int(start*sr); n=min(len(a),len(x)-k); x[k:k+n]+=a[:n]
# Original jump gesture dominates; gentler transposition than candidate A.
add(pitched(1.25,.59),0)
# A quiet rising answer from the same recording gives collection feedback.
answer=pitched(1.667,.105)
answer*=np.exp(-np.arange(len(answer))/sr/.10)
add(answer,.065)
# Follow the source's own dominant note for a very quiet rounded finish.
seg=src[int(.025*sr):int(.14*sr)]
spec=abs(np.fft.rfft(seg*np.hanning(len(seg))))
f=np.fft.rfftfreq(len(seg),1/sr); spec[(f<250)|(f>1700)]=0
base=f[np.argmax(spec)]
t=np.arange(int(.19*sr))/sr
finish=np.sin(2*np.pi*base*1.667*t)*(1-np.exp(-t/.007))*np.exp(-t/.043)*.045
add(finish,.095)
x[-int(.035*sr):]*=np.linspace(1,0,int(.035*sr))
# Keep playback level close to A rather than making the revision louder.
with wave.open(str(root/'A_SoftJumpCoin.wav'),'rb') as w:
    old=np.frombuffer(w.readframes(w.getnframes()),dtype='<i2').astype(float)/32768
oldrms=np.sqrt(np.mean(old**2)); rms=np.sqrt(np.mean(x*x))
x*=min(oldrms/rms,.50/max(abs(x)))
p=root/'A2_JumpBlendCoin.wav'
with wave.open(str(p),'wb') as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr); w.writeframes(np.round(x*32767).astype('<i2').tobytes())
with wave.open(str(p),'rb') as w:
    assert w.getnframes()==len(x) and w.getsampwidth()==2
assert np.isfinite(x).all() and abs(x).max()<1
print('WAV verified:',p,'duration',len(x)/sr,'peak',round(float(abs(x).max()),3))
