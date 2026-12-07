import pathlib,wave,numpy as np,json,hashlib
sr=44100;out=pathlib.Path('ArtPreviews/Audio/Stage02PoisonDrainV4');source=pathlib.Path('Assets/Resources/SHELL_SFX/stage02_poison_enter.wav')
with wave.open(str(source),'rb') as w:
 assert w.getsampwidth()==2 and w.getnchannels()==1 and w.getframerate()==sr
 x=np.frombuffer(w.readframes(w.getnframes()),'<i2').astype(float)/32768
# Only use the verified game recording. Remove DC and gently roll off high-frequency grit.
f=np.fft.rfftfreq(len(x),1/sr);h=(1-np.exp(-(f/55)**4))*np.exp(-(f/2400)**6);x=np.fft.irfft(np.fft.rfft(x)*h,len(x))
def segment(a,b,ratio):
 v=x[int(a*sr):int(b*sr)].copy();v=np.interp(np.arange(0,len(v)-1,ratio),np.arange(len(v)),v)
 fade=min(int(.012*sr),len(v)//5);v[:fade]*=np.sin(np.linspace(0,np.pi/2,fade))**2;v[-fade:]*=np.cos(np.linspace(0,np.pi/2,fade))**2
 v*=.065/(np.sqrt(np.mean(v*v))+1e-12)
 return v
# Reuse the source's real bubble gestures. Tail grows lower, quieter and more spaced.
y=np.zeros(int(1.50*sr));events=[(0,.0,.13,1.00,.9),(.115,.13,.30,1.02,.90),(.28,.34,.52,.95,.82),(.46,.13,.30,.86,.72),(.65,.52,.76,.84,.62),(.86,.34,.52,.73,.43),(1.075,.52,.76,.64,.24)]
for start,a,b,ratio,gain in events:
 v=segment(a,b,ratio);i=int(start*sr);n=min(len(v),len(y)-i);y[i:i+n]+=v[:n]*gain
# Tiny source-only reflection; smooth fades without distortion, added oscillators or noise.
base=y.copy();i=int(.025*sr);y[i:]+=base[:-i]*.055
y*=10**(-24/20)/(np.sqrt(np.mean(y*y))+1e-12)
if max(abs(y))>.43:y*=.43/max(abs(y))
y[:600]*=np.linspace(0,1,600);y[-1800:]*=np.linspace(1,0,1800)
def save(name,a):
 assert np.isfinite(a).all() and max(abs(a))<.95
 with wave.open(str(out/name),'wb') as w:w.setparams((1,2,sr,len(a),'NONE','not compressed'));w.writeframes((np.clip(a,-1,1)*32767).astype('<i2').tobytes())
save('PoisonDrain_FromActualEntry.wav',y)
# Reference is unmodified source content at its actual helper source+one-shot gains.
with wave.open(str(source),'rb') as w:original=np.frombuffer(w.readframes(w.getnframes()),'<i2').astype(float)/32768
compare=np.concatenate([original*.65*.65,np.zeros(int(.65*sr)),y])
save('Compare_ActualEntry_Then_NewDrain.wav',compare)
(out/'SourceAndProcessing.txt').write_text('Verified runtime route: Assets/Scripts/Player/PoisonSwim.cs -> SHELLSoundAuto.PlayPoisonEnter -> Resources/SHELL_SFX/stage02_poison_enter.wav. New drain uses ONLY samples from that recording. Smoothed source-bubble segments, gently declining pitch/amplitude with slower final bubbles. No generated tones, noise, crackle, impacts or jump layers. Comparison: original actual entry at helper gains0.65x0.65, pause, new drain. Preview only, no game bindings/assets changed. Source SHA256 '+hashlib.sha256(source.read_bytes()).hexdigest()+'\n',encoding='utf-8')
print('PASS: 1.50s drain derived exclusively from verified poison-entry WAV; PCM16 mono44.1kHz, peak',round(float(20*np.log10(max(abs(y)))),2),'dBFS; no clipping; source files unchanged.')
