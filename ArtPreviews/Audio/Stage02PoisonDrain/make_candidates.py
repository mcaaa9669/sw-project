import pathlib,wave,numpy as np,json
out=pathlib.Path('ArtPreviews/Audio/Stage02PoisonDrain');sr=44100;rng=np.random.default_rng(2021)
def read(p):
 with wave.open(str(p),'rb') as w:
  assert w.getframerate()==sr and w.getsampwidth()==2
  x=np.frombuffer(w.readframes(w.getnframes()),'<i2').astype(float)/32768
  return x.reshape(-1,w.getnchannels()).mean(axis=1)
jump=read('Assets/Resources/SHELL_SFX/02_jump.wav');poison=read('Assets/Resources/SHELL_SFX/stage02_poison_enter.wav')
def filtered(x,lo,hi):
 f=np.fft.rfftfreq(len(x),1/sr);h=(1-np.exp(-(f/max(lo,1))**4))*np.exp(-(f/hi)**4);return np.fft.irfft(np.fft.rfft(x)*h,len(x))
def noise(d,lo=170,hi=1700):
 x=filtered(rng.normal(size=int(d*sr)),lo,hi);return x/(np.std(x)+1e-12)
def add(y,x,start,gain=1):
 i=int(start*sr);n=min(len(x),len(y)-i)
 if n>0:y[i:i+n]+=gain*x[:n]
def bubble(d,f0,f1,g):
 t=np.arange(int(d*sr))/sr;tau=d*.21
 phase=2*np.pi*(f1*t+(f0-f1)*tau*(1-np.exp(-t/tau)))
 env=(1-np.exp(-t/.006))*np.exp(-t/(d*.24));env[-250:]*=np.linspace(1,0,250)
 return g*env*(np.sin(phase)+.15*np.sin(2*phase)+.04*np.sin(3*phase))
def stretch(x,ratio):return np.interp(np.arange(0,len(x)-1,ratio),np.arange(len(x)),x)
def flow(d,g,hi):
 t=np.arange(int(d*sr))/sr;e=(1-np.exp(-t/.06))*(np.maximum(0,1-t/d)**1.4)
 return noise(d,130,hi)*e*g*(.8+.15*np.sin(2*np.pi*6*t))
def water_reference(d):
 x=stretch(poison[::-1],len(poison)/(d*sr));x=filtered(x,140,1600);x[:700]*=np.linspace(0,1,700);x[-1800:]*=np.linspace(1,0,1800);return x
stats={}
def save(name,y,match=True):
 y[:600]*=np.linspace(0,1,600);y[-1400:]*=np.linspace(1,0,1400)
 if match:y*=10**(-23/20)/(np.sqrt(np.mean(y*y))+1e-12)
 if max(abs(y))>.55:y*=.55/max(abs(y))
 assert np.isfinite(y).all()
 with wave.open(str(out/name),'wb') as w:w.setparams((1,2,sr,len(y),'NONE','not compressed'));w.writeframes((np.clip(y,-1,1)*32767).astype('<i2').tobytes())
 stats[name]={'seconds':round(len(y)/sr,2),'peak_dbfs':round(float(20*np.log10(max(abs(y))+1e-12)),2),'rms_dbfs':round(float(20*np.log10(np.sqrt(np.mean(y*y))+1e-12)),2)}
 return y
# A: controlled light bubbling, gradually settling into a soft draining exhale.
y=np.zeros(int(1.65*sr));add(y,flow(1.38,.035,1850),.04);add(y,water_reference(1.10),.10,.12)
for st,f,g in [(.03,370,.14),(.19,330,.115),(.40,300,.11),(.65,270,.105),(.94,235,.09),(1.23,210,.065)]:add(y,bubble(.17,f,f*.56,g),st)
add(y,stretch(jump,1.18),.015,.025)
a=save('A_Soft_Bubble_Drain.wav',y)
# B: thicker viscous bubbles, lower and rounded, without sharp sloshes or crackle.
y=np.zeros(int(1.50*sr));add(y,flow(1.28,.025,1250),.04);add(y,water_reference(1.18),.04,.10)
for st,f,g in [(.025,290,.17),(.22,265,.16),(.48,240,.145),(.79,220,.13),(1.11,195,.09)]:add(y,bubble(.22,f,f*.50,g),st)
add(y,stretch(jump,.88),.02,.016)
b=save('B_Round_Thick_Gurgle.wav',y)
# C: airy magical bubbles sharing the main jump's upper-mid upward gesture.
y=np.zeros(int(1.75*sr));add(y,flow(1.40,.023,2200),.08);add(y,water_reference(1.05),.16,.10)
for st,f,g in [(.02,440,.11),(.16,470,.095),(.34,395,.09),(.55,350,.095),(.80,310,.08),(1.08,280,.07),(1.36,245,.045)]:add(y,bubble(.16,f,f*.66,g),st)
add(y,stretch(jump,1.12),.01,.04)
c=save('C_Light_Magic_Bubbles.wav',y)
comparison=np.concatenate([jump*.38,np.zeros(int(.4*sr)),poison*.65,np.zeros(int(.5*sr)),a,np.zeros(int(.5*sr)),b,np.zeros(int(.5*sr)),c])
save('Compare_Jump_PoisonEnter_A_B_C.wav',comparison,False)
(out/'metrics.json').write_text(json.dumps(stats,indent=2),encoding='utf-8')
(out/'Notes.txt').write_text('PREVIEW ONLY: no game audio assets, scenes or event hookups changed. Original 02_jump.wav and stage02_poison_enter.wav inspected. Candidates use quiet filtered layers of those sources with synthesized rounded bubbles and smooth band-limited flow. Comparison: jump at0.38, poison entry at0.65, A,B,C. No lever click included. PCM16 mono44100Hz.\n',encoding='utf-8')
print(json.dumps(stats,indent=2));print('PASS: 3 drain candidates and reference comparison written; matched candidate RMS, no clipping. Assets unchanged.')
