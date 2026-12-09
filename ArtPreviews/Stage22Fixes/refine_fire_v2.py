from pathlib import Path
import numpy as np,wave
out=Path('ArtPreviews/Audio/FireAndRuneCandidates');sr=44100;rng=np.random.default_rng(610)
def noise(n):
 a=rng.normal(0,1,n)
 # A broad soft flame rush, with low-frequency turbulence, never brittle crackle.
 mid=np.convolve(a,np.ones(9)/9,mode='same');low=np.convolve(a,np.ones(140)/140,mode='same')
 return .8*mid+1.4*low

def save(name,x):
 x[:round(.003*sr)]*=np.linspace(0,1,round(.003*sr));x[-round(.035*sr):]*=np.linspace(1,0,round(.035*sr))
 x*=.56/max(abs(x).max(),1e-9)
 assert np.isfinite(x).all() and abs(x).max()<1
 with wave.open(str(out/name),'wb') as w:w.setnchannels(1);w.setsampwidth(2);w.setframerate(sr);w.writeframes(np.round(x*32767).astype('<i2').tobytes())
 print(name,len(x)/sr,'seconds')
# Ignition: small soft catch, then quick expansion of a flame puff.
d=.44;t=np.arange(round(d*sr))/sr
freq=200+180*(1-np.exp(-t/.055));phase=2*np.pi*np.cumsum(freq)/sr
env=(1-np.exp(-t/.008))*np.exp(-t/.095)
rush=np.sin(np.pi*np.minimum(t/.36,1))**1.1*np.exp(-t/.20)
on=.28*np.sin(phase+.18*np.sin(phase*2))*env+noise(len(t))*rush*.95
save('Fire_On_V2_FlamePuff.wav',on)
# Extinction: compressed air/smothered flame, falling into a soft sigh.
d=.39;t=np.arange(round(d*sr))/sr
freq=290-150*(1-np.exp(-t/.04));phase=2*np.pi*np.cumsum(freq)/sr
env=(1-np.exp(-t/.005))*np.exp(-t/.09)
off=.15*np.sin(phase)*env+noise(len(t))*(1-np.exp(-t/.005))*np.exp(-t/.10)*1.0
save('Fire_Off_V2_Smother.wav',off)
