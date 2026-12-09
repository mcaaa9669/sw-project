from pathlib import Path
import numpy as np,wave
sr=44100;out=Path('ArtPreviews/Audio/FireAndRuneCandidates');rng=np.random.default_rng(710)
def pluck(f0,f1,d,g,decay):
 t=np.arange(round(sr*d))/sr
 freq=f1+(f0-f1)*np.exp(-t/.027);phase=2*np.pi*np.cumsum(freq)/sr
 env=(1-np.exp(-t/.0035))*np.exp(-t/decay)*np.minimum(1,(d-t)/.022)
 return (np.sin(phase+.21*np.sin(phase*2)*np.exp(-t/.032))+.10*np.sin(2*phase)*np.exp(-t/.025))*env*g

def render(name,d,layers,on):
 x=np.zeros(round(d*sr))
 for start,a in layers:
  k=round(start*sr);n=min(len(a),len(x)-k);x[k:k+n]+=a[:n]
 t=np.arange(len(x))/sr;noise=rng.normal(size=len(x))
 for width in [27,17]:noise=np.convolve(noise,np.ones(width)/width,mode='same')
 puff=(1-np.exp(-t/.006))*np.exp(-t/(.065 if on else .055))
 if on:puff+=.25*np.exp(-((t-.055)/.025)**2)
 x+=noise*puff*.23
 x[-round(.025*sr):]*=np.linspace(1,0,round(.025*sr))
 assert np.isfinite(x).all() and abs(x).max()<.9
 with wave.open(str(out/name),'wb') as w:
  w.setnchannels(1);w.setsampwidth(2);w.setframerate(sr);w.writeframes(np.round(x*32767).astype('<i2').tobytes())
 with wave.open(str(out/name)) as w:assert w.getnframes()==len(x)
 print(name,round(len(x)/sr,3),'seconds; peak',round(float(abs(x).max()),3))
 return x
on=render('Fire_On_V7_CuteFlamePop.wav',.31,[(0,pluck(330,392,.14,.43,.037)),(.05,pluck(392,523,.22,.30,.045))],True)
off=render('Fire_Off_V7_CuteFlamePoof.wav',.29,[(0,pluck(392,294,.17,.39,.043)),(.05,pluck(294,220,.20,.17,.035))],False)
a=np.concatenate([on,np.zeros(round(.55*sr)),off])
with wave.open(str(out/'Fire_V7_On_Then_Off.wav'),'wb') as w:
 w.setnchannels(1);w.setsampwidth(2);w.setframerate(sr);w.writeframes(np.round(a*32767).astype('<i2').tobytes())
print('Preview only: no game assets or scenes modified.')
