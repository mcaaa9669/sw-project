from pathlib import Path
import numpy as np,wave
out=Path('ArtPreviews/Audio/FireAndRuneCandidates');out.mkdir(parents=True,exist_ok=True);sr=44100;rng=np.random.default_rng(26)
def glide(f0,f1,d,g):
 t=np.arange(round(sr*d))/sr;u=t/d;freq=f0+(f1-f0)*(1-(1-u)**2);phase=2*np.pi*np.cumsum(freq)/sr
 env=np.sin(np.pi*u)**1.15*np.minimum(1,(d-t)/.03)
 return (np.sin(phase+.24*np.sin(phase*2)*np.exp(-t/.05))+.11*np.sin(phase*2)*np.exp(-t/.04))*env*g
def air(d,g):
 t=np.arange(round(sr*d))/sr;n=rng.normal(0,1,len(t));n=np.convolve(n,np.ones(25)/25,mode='same')
 return n*np.sin(np.pi*t/d)**1.5*g

def save(name,a):
 a[-round(.02*sr):]*=np.linspace(1,0,round(.02*sr));assert abs(a).max()<.9 and np.isfinite(a).all()
 with wave.open(str(out/name),'wb') as w:w.setnchannels(1);w.setsampwidth(2);w.setframerate(sr);w.writeframes(np.round(a*32767).astype('<i2').tobytes())
 print(name,round(len(a)/sr,3),'sec, peak',round(float(abs(a).max()),3))
on=glide(247,523,.34,.35)+air(.34,.12)
off=glide(349,165,.30,.29)+air(.30,.14)
rune=glide(440,659,.32,.34)
t=np.arange(len(rune))/sr;rune+=np.sin(2*np.pi*880*t)*np.sin(np.pi*t/.32)**2*.035
save('Fire_On_SoftIgnition.wav',on);save('Fire_Off_SoftExtinguish.wav',off);save('GravityRune_TouchActivate.wav',rune)
save('Fire_On_Then_Off_Comparison.wav',np.concatenate([on,np.zeros(round(.55*sr)),off]))
