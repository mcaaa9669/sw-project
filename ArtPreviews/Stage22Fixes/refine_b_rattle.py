from pathlib import Path
import wave,numpy as np,re
out=Path('ArtPreviews/Audio/Stage22ElevatorBlocked');sr=44100
# Match the main scene elevator's actual shake timing for the preview.
s=Path('Assets/Scenes/Stages/Stage02.unity').read_text()
doc=re.search(r'^--- !u!114 &662908314\n.*?(?=^--- !u!|\Z)',s,re.M|re.S)
assert doc
interval=float(re.search(r'  rattleInterval: ([^\n]+)',doc[0])[1]);shake=float(re.search(r'  rattleDuration: ([^\n]+)',doc[0])[1])
duration=round(shake+.025,3)
x=np.zeros(round(sr*duration))
def knock(start,f,end,d,gain):
 t=np.arange(round(d*sr))/sr
 # Rounded, lightly woody/elastic knock: restrained pitch movement, no metallic noise.
 freq=end+(f-end)*np.exp(-t/.025)
 phase=2*np.pi*np.cumsum(freq)/sr
 env=(1-np.exp(-t/.0028))*np.exp(-t/.025)*np.minimum(1,(d-t)/.014)
 tone=(np.sin(phase+.42*np.sin(phase*2)*np.exp(-t/.018))+.16*np.sin(2*phase)*np.exp(-t/.022)+.045*np.sin(3*phase)*np.exp(-t/.012))
 a=tone*env*gain
 k=round(start*sr);n=min(len(a),len(x)-k);x[k:k+n]+=a[:n]
knock(0,392,349,.112,.53)
knock(.068,349,311,.112,.44)
knock(.136,294,262,.112,.31)
x[-round(.02*sr):]*=np.linspace(1,0,round(.02*sr))
def save(name,a):
 assert np.isfinite(a).all() and abs(a).max()<.9
 with wave.open(str(out/name),'wb') as w:
  w.setnchannels(1);w.setsampwidth(2);w.setframerate(sr);w.writeframes(np.round(a*32767).astype('<i2').tobytes())
 with wave.open(str(out/name)) as w:assert w.getnframes()==len(a)
 print(name,round(len(a)/sr,3),'sec; peak',round(float(abs(a).max()),3))
save('B2_SoftRattle_Refined.wav',x)
repeat=np.zeros(round(sr*(interval*4+duration+.3)))
for i in range(5):
 k=round(i*interval*sr);repeat[k:k+len(x)]+=x
save('B2_SoftRattle_RepeatPreview.wav',repeat)
print('Main scene shake interval',interval,'shake duration',shake,'; preview only, no game assets or scene changes.')
