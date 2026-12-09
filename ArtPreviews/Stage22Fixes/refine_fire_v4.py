from pathlib import Path
import numpy as np,wave
sr=44100;out=Path('ArtPreviews/Audio/FireAndRuneCandidates');rng=np.random.default_rng(410)
def breath(n):
 a=rng.normal(size=n)
 # Continuous flame/air texture rather than discrete crackles or breakage.
 mid=np.convolve(a,np.ones(19)/19,mode='same');mid=np.convolve(mid,np.ones(11)/11,mode='same')
 low=np.convolve(a,np.ones(101)/101,mode='same')
 return .8*mid+.7*low

def save(name,x):
 x[:round(.004*sr)]*=np.linspace(0,1,round(.004*sr));x[-round(.035*sr):]*=np.linspace(1,0,round(.035*sr))
 x*=.48/max(abs(x).max(),1e-9)
 assert np.isfinite(x).all() and abs(x).max()<1
 with wave.open(str(out/name),'wb') as w:
  w.setnchannels(1);w.setsampwidth(2);w.setframerate(sr);w.writeframes(np.round(x*32767).astype('<i2').tobytes())
 with wave.open(str(out/name)) as w:assert w.getnframes()==len(x)
 print(name,round(len(x)/sr,3),'seconds')
 return x
# Soft ignition catches and expands; warm rounded body keeps the game's cute tone.
d=.42;t=np.arange(round(d*sr))/sr
rush=(1-np.exp(-t/.007))*np.exp(-t/.085)
rush+=.48*np.exp(-((t-.11)/.065)**2)
freq=190+100*(1-np.exp(-t/.025));phase=2*np.pi*np.cumsum(freq)/sr
body=np.sin(phase+.12*np.sin(2*phase))*(1-np.exp(-t/.004))*np.exp(-t/.045)*.11
on=save('Fire_On_V4_WarmFlame.wav',breath(len(t))*rush*.85+body)
# A compressed puff then airy loss of flame, without a pitched descending melody.
d=.36;t=np.arange(round(d*sr))/sr
hush=(1-np.exp(-t/.005))*np.exp(-t/.065)
freq=210-65*(1-np.exp(-t/.022));phase=2*np.pi*np.cumsum(freq)/sr
body=np.sin(phase)*(1-np.exp(-t/.004))*np.exp(-t/.036)*.075
off=save('Fire_Off_V4_SoftFlameHush.wav',breath(len(t))*hush*.95+body)
pair=np.concatenate([on,np.zeros(round(.55*sr)),off])
with wave.open(str(out/'Fire_V4_On_Then_Off.wav'),'wb') as w:
 w.setnchannels(1);w.setsampwidth(2);w.setframerate(sr);w.writeframes(np.round(pair*32767).astype('<i2').tobytes())
print('Preview only; no game assets or scene changed.')
