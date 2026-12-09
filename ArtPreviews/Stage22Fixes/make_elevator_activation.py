from pathlib import Path
import wave,numpy as np
out=Path('ArtPreviews/Audio/Stage22ElevatorActivation');out.mkdir(parents=True,exist_ok=True);sr=44100
x=np.zeros(round(.43*sr))
def knock(start,f,end,d,gain,decay=.025):
 t=np.arange(round(d*sr))/sr
 freq=end+(f-end)*np.exp(-t/.025);phase=2*np.pi*np.cumsum(freq)/sr
 env=(1-np.exp(-t/.0028))*np.exp(-t/decay)*np.minimum(1,(d-t)/.018)
 tone=np.sin(phase+.42*np.sin(phase*2)*np.exp(-t/.018))+.16*np.sin(2*phase)*np.exp(-t/.022)+.045*np.sin(3*phase)*np.exp(-t/.012)
 a=tone*env*gain;k=round(start*sr);n=min(len(a),len(x)-k);x[k:k+n]+=a[:n]
# Same soft woody/elastic texture as B2; rise instead of descending/stalling.
knock(0,311,349,.112,.40)
knock(.068,349,392,.12,.46)
knock(.140,440,523.25,.25,.51,.058)
x[-round(.025*sr):]*=np.linspace(1,0,round(.025*sr))
def save(p,a):
 assert np.isfinite(a).all() and abs(a).max()<.9
 with wave.open(str(p),'wb') as w:
  w.setnchannels(1);w.setsampwidth(2);w.setframerate(sr);w.writeframes(np.round(a*32767).astype('<i2').tobytes())
 with wave.open(str(p)) as w:assert w.getnframes()==len(a)
 print(p.name,round(len(a)/sr,3),'seconds, peak',round(float(abs(a).max()),3))
save(out/'Elevator_Activate_BTheme.wav',x)
with wave.open('ArtPreviews/Audio/Stage22ElevatorBlocked/B2_SoftRattle_Refined.wav') as w:
 b=np.frombuffer(w.readframes(w.getnframes()),dtype='<i2').astype(float)/32768
comparison=np.concatenate([b,np.zeros(round(.6*sr)),x])
save(out/'Blocked_Then_Activate_Comparison.wav',comparison)
