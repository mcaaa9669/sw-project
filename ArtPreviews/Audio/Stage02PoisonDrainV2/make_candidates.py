import numpy as np,wave,pathlib,json
sr=44100;out=pathlib.Path('ArtPreviews/Audio/Stage02PoisonDrainV2')
def liquid(d,start,end,g,rate=18,depth=.11):
 t=np.arange(int(sr*d))/sr;u=t/d
 # Continuous sine resonances only: zero-ended envelope, no sampled impacts or noise.
 f=end+(start-end)*(1-u)**1.6
 f*=1+depth*np.sin(2*np.pi*(rate*t-2*t*t))*(np.sin(np.pi*u)**2)
 phase=2*np.pi*np.cumsum(f)/sr
 env=np.sin(np.pi*u)**2*np.exp(-1.8*u)
 return g*env*(np.sin(phase)+.10*np.sin(2*phase+.30*np.sin(2*np.pi*4*t)))
def add(y,x,start,g=1):
 i=int(start*sr);n=min(len(x),len(y)-i)
 if n>0:y[i:i+n]+=x[:n]*g
stats={}
def save(name,y):
 # A gentle moving-average of 12 samples softens any remaining high harmonics.
 y=np.convolve(y,np.ones(12)/12,'same')
 y*=10**(-23/20)/(np.sqrt(np.mean(y*y))+1e-12)
 if max(abs(y))>.36:y*=.36/max(abs(y))
 n=1500;y[:n]*=np.sin(np.linspace(0,np.pi/2,n))**2;y[-n:]*=np.cos(np.linspace(0,np.pi/2,n))**2
 assert max(abs(np.diff(y)))<.025 and max(abs(y))<.5
 with wave.open(str(out/name),'wb') as w:w.setparams((1,2,sr,len(y),'NONE','not compressed'));w.writeframes((y*32767).astype('<i2').tobytes())
 stats[name]={'duration':round(len(y)/sr,2),'peak_dbfs':round(float(20*np.log10(max(abs(y)))),2),'rms_dbfs':round(float(20*np.log10(np.sqrt(np.mean(y*y)))),2)}
# A: one continuous liquid draw-down, with small overlapping soft bubbling resonances.
y=np.zeros(int(1.35*sr));add(y,liquid(1.12,420,165,.12,24,.12),.02)
for st,d,f0,f1,g in [(.05,.32,505,350,.09),(.25,.35,455,300,.08),(.48,.37,390,240,.07),(.75,.36,315,190,.055)]:add(y,liquid(d,f0,f1,g,14,.075),st)
add(y,liquid(.50,175,130,.055,9,.04),.72)
save('A_Poison_DrawDown_Soft.wav',y)
# B: slow viscous gloop flowing downward; rounder, lower and more gently separated.
y=np.zeros(int(1.50*sr));add(y,liquid(1.27,335,150,.07,13,.16),.03)
for st,d,f0,f1,g in [(.01,.42,445,240,.13),(.32,.45,405,220,.12),(.66,.47,350,185,.10),(1.00,.38,285,165,.065)]:add(y,liquid(d,f0,f1,g,11,.09),st)
save('B_Poison_Viscous_Gloop_Soft.wav',y)
(out/'metrics.json').write_text(json.dumps(stats,indent=2),encoding='utf-8')
(out/'Notes.txt').write_text('Preview-only V2. Palette based on measured poison-entry resonances near 370-500Hz; all-new smooth sine-based liquid FM synthesis. No jump sample, no poison sample, no noise, impact, crackle, sparkle, distortion or hard transient layers. No game assets or scene edits. Mono PCM16 44100Hz.\n',encoding='utf-8')
print(json.dumps(stats,indent=2));print('PASS: unclipped PCM WAVs; smooth onset/tail; no noise/sample/impact layers.')
