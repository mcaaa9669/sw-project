from pathlib import Path
import numpy as np,wave
sr=44100;out=Path('ArtPreviews/Audio/FireAndRuneCandidates');rng=np.random.default_rng(6106)
def make(name,d,f0,f1,on):
 t=np.arange(round(sr*d))/sr;freq=f1+(f0-f1)*np.exp(-t/.04);phase=2*np.pi*np.cumsum(freq)/sr
 env=(1-np.exp(-t/.004))*np.exp(-t/(.065 if on else .055))
 voice=(np.sin(phase+.24*np.sin(2*phase)*np.exp(-t/.04))+.12*np.sin(2*phase)*np.exp(-t/.035))*env*.43
 # Smooth flame breath is a supporting texture, not the main sound.
 n=rng.normal(size=len(t))
 n=np.convolve(n,np.hanning(23)/np.hanning(23).sum(),mode='same')
 n=np.convolve(n,np.ones(9)/9,mode='same')
 puff=(1-np.exp(-t/(.008 if on else .003)))*np.exp(-t/(.085 if on else .06))
 if on:puff+=.32*np.exp(-((t-.075)/.038)**2)
 x=voice+n*puff*.30
 x[:round(.003*sr)]*=np.linspace(0,1,round(.003*sr));x[-round(.03*sr):]*=np.linspace(1,0,round(.03*sr))
 assert np.isfinite(x).all() and abs(x).max()<.9
 with wave.open(str(out/name),'wb') as w:w.setnchannels(1);w.setsampwidth(2);w.setframerate(sr);w.writeframes(np.round(x*32767).astype('<i2').tobytes())
 print(name,d,'seconds, peak',round(float(abs(x).max()),3))
make('Fire_On_V6_JumpTheme_Flame.wav',.38,294,440,True)
make('Fire_Off_V6_JumpTheme_Snuff.wav',.33,349,196,False)
