import pathlib,wave,numpy as np,json
out=pathlib.Path('ArtPreviews/Audio/Stage18TorchSolved');sr=44100;rng=np.random.default_rng(1808)
def read(p):
 with wave.open(str(p),'rb') as w:
  assert w.getsampwidth()==2 and w.getframerate()==sr
  x=np.frombuffer(w.readframes(w.getnframes()),'<i2').astype(float)/32768
  return x.reshape(-1,w.getnchannels()).mean(axis=1)
jump=read('Assets/Resources/SHELL_SFX/02_jump.wav');lever=read('Assets/SHELL_SFX8_20261125/Resources/SHELL_SFX8/lever_round_on.wav')
def tone(d,f0,f1,gain):
 t=np.arange(int(d*sr))/sr;phase=2*np.pi*(f0*t+(f1-f0)*t*t/(2*d));env=(1-np.exp(-t/.009))*np.exp(-t/(d*.29));env[-500:]*=np.linspace(1,0,500)
 return gain*env*(np.sin(phase)+.12*np.sin(2*phase)+.035*np.sin(3*phase))
def noise(d,lo,hi):
 n=int(d*sr);x=rng.normal(0,1,n);f=np.fft.rfftfreq(n,1/sr);h=(1-np.exp(-(f/lo)**4))*np.exp(-(f/hi)**4);y=np.fft.irfft(np.fft.rfft(x)*h,n);return y/(np.std(y)+1e-12)
def add(y,x,start,g=1):
 i=int(start*sr);n=min(len(x),len(y)-i)
 if n>0:y[i:i+n]+=x[:n]*g
metrics={}
def save(name,y):
 assert np.isfinite(y).all() and max(abs(y))<.95
 with wave.open(str(out/name),'wb') as w:w.setparams((1,2,sr,len(y),'NONE','not compressed'));w.writeframes((np.clip(y,-1,1)*32767).astype('<i2').tobytes())
 metrics[name]={'duration_s':round(len(y)/sr,3),'peak_dbfs':round(20*np.log10(max(abs(y))+1e-12),2),'rms_dbfs':round(20*np.log10(np.sqrt(np.mean(y*y))+1e-12),2)}
# Completion: compact upward rounded notes based on jump's 300->500 Hz range,
# with a warm floor-settle pop; sparse overtones instead of a loud fanfare.
solved=np.zeros(int(.85*sr))
add(solved,tone(.26,325,430,.17),0)
add(solved,tone(.24,437.5,462,.13),.13)
add(solved,tone(.38,525,525,.12),.25)
add(solved,tone(.27,262.5,245,.08),.34)
# A quiet layer of the original main jump preserves the existing timbre.
resampled=np.interp(np.arange(0,len(jump)-1,1.05),np.arange(len(jump)),jump)
add(solved,resampled,.015,.035)
# Subtle breath at the moment the platform appears.
n=int(.20*sr);t=np.arange(n)/sr
add(solved,noise(.20,280,1500)*(1-np.exp(-t/.012))*np.exp(-t/.038)*.025,.32)
# Quiet short reflection, not a long reverb tail.
base=solved.copy();add(solved,base,.055,.10);add(solved,base,.11,.045)
solved*=10**(-22/20)/(np.sqrt(np.mean(solved*solved))+1e-12)
if max(abs(solved))>.42:solved*=.42/max(abs(solved))
solved[-900:]*=np.linspace(1,0,900)
save('TorchPuzzle_Complete_JumpTheme.wav',solved)
# Separate preview ignition layer: soft warm whoof followed by tiny ember crackle.
n=int(.30*sr);t=np.arange(n)/sr
fire=noise(.30,350,3300)*(1-np.exp(-t/.014))*np.exp(-t/.065)*.10
for st in [.07,.13,.19]:
 k=int(.016*sr);q=np.arange(k)/sr;add(fire,noise(.016,900,4400)*np.exp(-q/.0035)*.025,st)
fire[-500:]*=np.linspace(1,0,500)
save('Preview_TorchIgnition_Layer.wav',fire)
# Mix keeps exact existing lever playback gain; completion starts later so attack is clear.
mix=np.zeros(int(1.20*sr));add(mix,lever,0,.65);add(mix,fire,.10);add(mix,solved,.28)
if max(abs(mix))>.85:mix*=.85/max(abs(mix))
save('Preview_Lever_Fire_Then_Complete.wav',mix)
# Actual jump at game gain, then completion alone for palette comparison.
ref=np.concatenate([jump*.38,np.zeros(int(.55*sr)),solved])
save('Compare_MainJump_Then_Complete.wav',ref)
(out/'metrics.json').write_text(json.dumps(metrics,indent=2),encoding='utf-8')
(out/'Notes.txt').write_text('Preview-only. Main completion: TorchPuzzle_Complete_JumpTheme.wav. Mixture: existing lever_round_on at game gain0.65, newly synthesized short ignition at0.10s, completion at0.28s. Ignition is a preview layer, not a claim of an existing in-game fire SFX. Main-jump comparison uses actual 02_jump.wav at game gain0.38. No gameplay bindings, source assets or scenes modified. All outputs WAV PCM16 mono44.1kHz.\n',encoding='utf-8')
print(json.dumps(metrics,indent=2));print('PASS: finite, unclipped mono 44.1kHz PCM16 WAVs. Existing lever, fire preview and completion remain separate layers; completion onset delayed to preserve first two attacks.')
