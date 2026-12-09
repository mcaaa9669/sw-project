from pathlib import Path
import numpy as np,wave
out=Path('ArtPreviews/Audio/PortalTravelCandidates');out.mkdir(parents=True,exist_ok=True);sr=44100
# Warm rounded FM, compatible with the game's jump/blocked sounds but no reused jump recording.
def glide(a,b,d,g,mode=0):
 t=np.arange(round(d*sr))/sr;u=t/d
 freq=a+(b-a)*(u*u*(3-2*u))
 phase=2*np.pi*np.cumsum(freq)/sr
 env=np.sin(np.pi*np.clip(u,0,1))**.75
 env*=np.minimum(1,t/.007)*np.minimum(1,(d-t)/.022)
 voice=np.sin(phase+.28*np.sin(2*phase)*np.exp(-t/.07))+.10*np.sin(phase*2)*np.exp(-t/.05)
 if mode:voice+=.045*np.sin(phase*3)*np.exp(-t/.025)
 return voice*env*g
def render(name,d,layers):
 x=np.zeros(round(d*sr))
 for start,a in layers:
  k=round(start*sr);n=min(len(a),len(x)-k);x[k:k+n]+=a[:n]
 x[-round(.02*sr):]*=np.linspace(1,0,round(.02*sr))
 if abs(x).max()>.58:x*=.58/abs(x).max()
 p=out/name
 with wave.open(str(p),'wb') as w:
  w.setnchannels(1);w.setsampwidth(2);w.setframerate(sr);w.writeframes(np.round(x*32767).astype('<i2').tobytes())
 with wave.open(str(p)) as w:assert w.getnframes()==len(x)
 assert np.isfinite(x).all() and abs(x).max()<.9
 print(name,round(len(x)/sr,3),'seconds; peak',round(float(abs(x).max()),3))
render('A_SoftPortal_Whoop.wav',.43,[(0,glide(587,262,.17,.38)),(.17,glide(349,784,.22,.40)),(.25,glide(1046,1046,.14,.075))])
render('B_BubblePortal_Plop.wav',.46,[(0,glide(440,294,.13,.39,1)),(.115,glide(659,330,.11,.30,1)),(.20,glide(392,880,.21,.37,1))])
render('C_QuietSpirit_Portal.wav',.40,[(0,glide(523,330,.17,.34)),(.16,glide(392,659,.20,.36)),(.19,glide(784,988,.17,.08))])
