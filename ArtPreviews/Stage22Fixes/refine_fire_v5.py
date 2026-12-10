from pathlib import Path
import numpy as np,wave
sr=44100;out=Path('ArtPreviews/Audio/FireAndRuneCandidates');rng=np.random.default_rng(510)
def band_air(n,brightness=1):
 raw=rng.normal(size=n)
 # Smooth broadband combustion air; no isolated clicks or brittle transients.
 air=np.convolve(raw,np.hanning(13)/np.hanning(13).sum(),mode='same')
 bass=np.convolve(raw,np.ones(121)/121,mode='same')
 return air*.85*brightness+bass*1.6

def save(name,x):
 x[:round(.004*sr)]*=np.linspace(0,1,round(.004*sr));x[-round(.04*sr):]*=np.linspace(1,0,round(.04*sr))
 x=np.tanh(x*.9);x*=.58/max(abs(x).max(),1e-9)
 assert np.isfinite(x).all() and abs(x).max()<1
 with wave.open(str(out/name),'wb') as w:
  w.setnchannels(1);w.setsampwidth(2);w.setframerate(sr);w.writeframes(np.round(x*32767).astype('<i2').tobytes())
 print(name,round(len(x)/sr,3),'seconds')
 return x
# IGNITION: expanding combustion puff followed by a brief soft flame flutter.
d=.57;t=np.arange(round(d*sr))/sr
catch=(1-np.exp(-t/.004))*np.exp(-t/.045)
flare=1.6*(1-np.exp(-t/.028))*np.exp(-t/.14)
flutter=1+.13*np.sin(2*np.pi*27*t)+.08*np.sin(2*np.pi*43*t)
air=band_air(len(t));low=band_air(len(t),.25)
ignition=air*(.35*catch+flare)*flutter
ignition+=low*.25*np.exp(-((t-.075)/.055)**2)
on=save('Fire_On_V5_Flare.wav',ignition)
# EXTINGUISH: a short low pressure puff, then a brighter airy hiss fading away.
d=.43;t=np.arange(round(d*sr))/sr
puff=(1-np.exp(-t/.003))*np.exp(-t/.042)
hiss=(1-np.exp(-t/.012))*np.exp(-t/.095)
raw=rng.normal(size=len(t));bright=np.convolve(raw,np.ones(5)/5,mode='same')
low=np.convolve(raw,np.ones(121)/121,mode='same')
off=save('Fire_Off_V5_Snuff.wav',low*puff*2.0+bright*hiss*.50)
pair=np.concatenate([on,np.zeros(round(.65*sr)),off])
with wave.open(str(out/'Fire_V5_On_Then_Off.wav'),'wb') as w:
 w.setnchannels(1);w.setsampwidth(2);w.setframerate(sr);w.writeframes(np.round(pair*32767).astype('<i2').tobytes())
print('No melodic oscillators, no crackle/click layers. Preview only.')
