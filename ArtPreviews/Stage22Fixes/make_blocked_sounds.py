from pathlib import Path
import numpy as np,wave
out=Path('ArtPreviews/Audio/Stage22ElevatorBlocked');out.mkdir(parents=True,exist_ok=True)
sr=44100
with wave.open('Assets/Resources/SHELL_SFX/02_jump.wav','rb') as w:
 source=np.frombuffer(w.readframes(w.getnframes()),dtype='<i2').astype(float)/32768
print('Reference jump:',len(source)/sr,'seconds; creating distinct short blocked cues, no noise/crackle.')
def note(f,end,dur,gain):
 t=np.arange(int(sr*dur))/sr
 # Gentle rounded FM/plucked tone. No metal, noise or brittle transients.
 freq=end+(f-end)*np.exp(-t/.040)
 phase=2*np.pi*np.cumsum(freq)/sr
 env=(1-np.exp(-t/.004))*np.exp(-t/(dur/4))*np.minimum(1,(dur-t)/.025)
 return (np.sin(phase+.24*np.sin(phase*2)*np.exp(-t/.045))+.12*np.sin(phase*2))*env*gain
def render(name,duration,events):
 x=np.zeros(int(duration*sr))
 for start,a in events:
  k=int(start*sr);n=min(len(a),len(x)-k);x[k:k+n]+=a[:n]
 x[-int(.025*sr):]*=np.linspace(1,0,int(.025*sr))
 if abs(x).max()>.65:x*=.65/abs(x).max()
 p=out/name
 with wave.open(str(p),'wb') as w:
  w.setnchannels(1);w.setsampwidth(2);w.setframerate(sr);w.writeframes(np.round(x*32767).astype('<i2').tobytes())
 assert np.isfinite(x).all() and abs(x).max()<1
 print(name,duration,'sec; peak',round(float(abs(x).max()),3))
render('A_SoftStall.wav',.46,[(0,note(440,510,.12,.41)),(.075,note(495,530,.13,.38)),(.165,note(440,247,.255,.42))])
render('B_CuteDoubleKnock.wav',.39,[(0,note(587,440,.13,.43)),(.085,note(494,330,.15,.40)),(.17,note(330,262,.18,.27))])
render('C_WobblyAttempt.wav',.54,[(0,note(330,392,.14,.35)),(.09,note(392,440,.13,.35)),(.175,note(440,494,.12,.31)),(.255,note(440,220,.25,.42))])
