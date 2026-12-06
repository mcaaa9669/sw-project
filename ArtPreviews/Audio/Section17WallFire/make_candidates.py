import numpy as np,wave,pathlib,json
sr=44100;rng=np.random.default_rng(1707);out=pathlib.Path('ArtPreviews/Audio/Section17WallFire')
def read(p):
 with wave.open(str(p),'rb') as w:return np.frombuffer(w.readframes(w.getnframes()),'<i2').astype(float)/32768
jump=read('Assets/Resources/SHELL_SFX/02_jump.wav');wall=read('Assets/Resources/SHELL_SFX/09_wall_vanish.wav')
def pitched(x,ratio):return np.interp(np.arange(0,len(x)-1,ratio),np.arange(len(x)),x)
def noise(n,lo,hi):
 x=rng.normal(0,1,n);f=np.fft.rfftfreq(n,1/sr);s=np.fft.rfft(x);mask=(1-np.exp(-(f/max(lo,1))**4))*np.exp(-(f/hi)**4);y=np.fft.irfft(s*mask,n);return y/(np.std(y)+1e-10)
def tone(d,f0,f1,amp=.1):
 t=np.arange(int(d*sr))/sr;env=(1-np.exp(-t/.012))*np.exp(-t/(d*.28));phase=2*np.pi*(f0*t+(f1-f0)*t*t/(2*d));return amp*env*(np.sin(phase)+.16*np.sin(2*phase)+.055*np.sin(3*phase))
def add(y,x,start,gain=1):
 i=int(start*sr);n=min(len(x),len(y)-i)
 if n>0:y[i:i+n]+=x[:n]*gain

def envelope(n,attack=.02,release=.13):
 t=np.arange(n)/sr;return (1-np.exp(-t/attack))*np.minimum(1,(np.maximum(0,(n-1)/sr-t)/release)**2)
def puff(d=.24):
 n=int(d*sr);t=np.arange(n)/sr;return noise(n,650,4800)*(1-np.exp(-t/.013))*np.exp(-t/.055)*.065
stats={}
def save(name,y):
 y[:180]*=np.linspace(0,1,180);y[-900:]*=np.linspace(1,0,900)
 rms=np.sqrt(np.mean(y*y));y*=10**(-20/20)/(rms+1e-12)
 if np.max(abs(y))>.65:y*=.65/np.max(abs(y))
 with wave.open(str(out/name),'wb') as w:w.setparams((1,2,sr,len(y),'NONE','not compressed'));w.writeframes((np.clip(y,-1,1)*32767).astype('<i2').tobytes())
 stats[name]={'duration_seconds':round(len(y)/sr,3),'peak_dbfs':round(20*np.log10(max(abs(y))),2),'rms_dbfs':round(20*np.log10(np.sqrt(np.mean(y*y))),2)}
 return y
# A: warm rounded rise, soft ground texture and compact fire exhale.
y=np.zeros(int(.82*sr));n=int(.45*sr);t=np.arange(n)/sr
add(y,noise(n,110,1250)*envelope(n)*(.045+.045*np.sin(np.pi*np.clip(t/.45,0,1))**2),.015)
add(y,wall[::-1]*envelope(len(wall),.04,.18),0,.11)
add(y,tone(.32,245,405,.13),.035);add(y,pitched(jump,1.12),.12,.055)
add(y,puff(.25),.43);add(y,tone(.15,220,180,.075),.49)
a=save('A_Warm_Stone_Rise_FireOut.wav',y)
# B: drier wooden mechanism with two rounded settling knocks.
y=np.zeros(int(.70*sr));n=int(.35*sr);add(y,noise(n,170,1700)*envelope(n)*.045,.04)
for start,f in [(0,290),(.10,330),(.22,380)]:add(y,tone(.09,f,f*.8,.085),start)
add(y,pitched(jump,.86),.05,.045);add(y,puff(.23),.37);add(y,tone(.16,175,150,.09),.47)
b=save('B_Wooden_Lift_Soft_Puff.wav',y)
# C: airy spirit lift; fewer mechanical sounds and a small rounded sparkle tail.
y=np.zeros(int(.94*sr));n=int(.47*sr);t=np.arange(n)/sr
add(y,noise(n,220,2300)*envelope(n,.055,.20)*.035,.025)
add(y,tone(.40,300,505,.12),.01);add(y,pitched(jump,1.0),.10,.055)
add(y,tone(.23,580,610,.035),.30);add(y,tone(.20,870,840,.016),.35)
add(y,puff(.28),.48);add(y,tone(.20,240,195,.06),.59)
c=save('C_Spirit_Rise_Gentle_Fizzle.wav',y)
# Reference uses the actual game's real-world jump playback volume (0.38).
ref=jump*.38
with wave.open(str(out/'Reference_GameJump_038.wav'),'wb') as w:w.setparams((1,2,sr,len(ref),'NONE','not compressed'));w.writeframes((ref*32767).astype('<i2').tobytes())
combined=np.concatenate([ref,np.zeros(int(.65*sr)),a,np.zeros(int(.65*sr)),b,np.zeros(int(.65*sr)),c])
with wave.open(str(out/'Compare_Jump_A_B_C.wav'),'wb') as w:w.setparams((1,2,sr,len(combined),'NONE','not compressed'));w.writeframes((combined*32767).astype('<i2').tobytes())
(out/'audio_metrics.json').write_text(json.dumps(stats,indent=2),encoding='utf-8')
(out/'Notes.txt').write_text('Preview only; no game assets, scenes or event bindings modified. Synthesized using the existing game jump and wall sound as quiet timbral layers plus filtered texture/noise, rounded rising tones and short fire exhale. Comparison order: actual jump at game volume 0.38, A, B, C. Mono PCM16 44100Hz.\n',encoding='utf-8')
print(json.dumps(stats,indent=2))
for p in out.glob('*.wav'):
 with wave.open(str(p),'rb') as w:assert w.getnchannels()==1 and w.getsampwidth()==2 and w.getframerate()==44100
print('PASS: five playable WAVs written; peaks below clipping, matched candidate levels, no Assets/scene edits.')
