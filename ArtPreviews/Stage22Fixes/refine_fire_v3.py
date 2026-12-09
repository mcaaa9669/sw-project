from pathlib import Path
import numpy as np,wave
sr=44100;out=Path('ArtPreviews/Audio/FireAndRuneCandidates');rng=np.random.default_rng(1210)
def soft_air(n):
 a=rng.normal(size=n)
 # Remove sharp/brittle edges; only a very quiet, slowly varying breath remains.
 for k in [61,61,31]:a=np.convolve(a,np.ones(k)/k,mode='same')
 return a

def body(f0,f1,d,g,decay):
 t=np.arange(round(d*sr))/sr;u=t/d
 freq=f1+(f0-f1)*np.exp(-t/.035);phase=2*np.pi*np.cumsum(freq)/sr
 env=(1-np.exp(-t/.005))*np.exp(-t/decay)*np.minimum(1,(d-t)/.035)
 a=(np.sin(phase+.19*np.sin(phase*2)*np.exp(-t/.04))+.075*np.sin(phase*2)*np.exp(-t/.035))*env*g
 return a

def make(name,d,notes):
 x=np.zeros(round(d*sr))
 for start,a in notes:
  k=round(start*sr);n=min(len(a),len(x)-k);x[k:k+n]+=a[:n]
 t=np.arange(len(x))/sr
 x+=soft_air(len(x))*(1-np.exp(-t/.015))*np.exp(-t/.09)*.16
 x[-round(.035*sr):]*=np.linspace(1,0,round(.035*sr))
 assert np.isfinite(x).all() and abs(x).max()<.8
 with wave.open(str(out/name),'wb') as w:
  w.setnchannels(1);w.setsampwidth(2);w.setframerate(sr);w.writeframes(np.round(x*32767).astype('<i2').tobytes())
 with wave.open(str(out/name)) as w:assert w.getnframes()==len(x)
 print(name,round(len(x)/sr,3),'seconds; peak',round(float(abs(x).max()),3))
 return x
on=make('Fire_On_V3_CutePuff.wav',.34,[(0,body(262,349,.19,.43,.05)),(.065,body(349,494,.235,.27,.060))])
off=make('Fire_Off_V3_SoftPoof.wav',.32,[(0,body(349,220,.24,.36,.063)),(.055,body(262,175,.215,.16,.045))])
pair=np.concatenate([on,np.zeros(round(.55*sr)),off])
with wave.open(str(out/'Fire_V3_On_Then_Off.wav'),'wb') as w:
 w.setnchannels(1);w.setsampwidth(2);w.setframerate(sr);w.writeframes(np.round(pair*32767).astype('<i2').tobytes())
print('Preview only. No scene or runtime assets changed.')
