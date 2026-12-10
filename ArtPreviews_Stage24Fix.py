from pathlib import Path
import re,hashlib
p=Path('Assets/Scenes/Test/Stage02 _sh_lastlast.unity'); raw=p.read_bytes();s=raw.decode('utf-8-sig'); nl='\r\n' if '\r\n' in s else '\n';s=s.replace('\r\n','\n')
backup=Path('ArtPreviews/Stage24Fixes');backup.mkdir(parents=True,exist_ok=True)
bp=backup/'Stage02_lastlast_before_lever_wall.bytes'
if not bp.exists():bp.write_bytes(raw)
def get(id):
 m=re.search(r'^--- !u!\d+ &'+str(id)+r'[^\n]*\n.*?(?=^--- !u!|\Z)',s,re.M|re.S);assert m,id;return m[0]
def replace(id,fn):
 global s
 d=get(id);n=fn(d);assert n!=d,id;s=s.replace(d,n,1)
def prop(d,name,value=None,ref=None):
 pattern=r'(      propertyPath: '+re.escape(name)+r'\n      value:)([^\n]*)(\n      objectReference:)([^\n]*)'
 m=re.search(pattern,d);assert m,name
 new=m[1]+((' '+str(value)) if value is not None else m[2])+m[3]+((' {fileID: '+str(ref)+'}') if ref is not None else m[4])
 return d[:m.start()]+new+d[m.end():]
replace(107693865,lambda d:prop(d,'visibleIn',0))
wallguid='a8f7ef39530c4d7fa509c08b1aa253cb';component='2404607113182800467';newid='1160540148'
assert not re.search(r'^--- !u!\d+ &'+newid+r'\b',s,re.M)
def wall(d):
 d=prop(d,'m_Enabled',1)
 additions=''
 for name,value in [('moveInSpiritWorld',1)]:
  additions+=f'    - target: {{fileID: {component}, guid: {wallguid}, type: 3}}\n      propertyPath: {name}\n      value: {value}\n      objectReference: {{fileID: 0}}\n'
 return d.replace('    m_RemovedComponents:',additions+'    m_RemovedComponents:',1)
replace(1160540145,wall)
def button(d):
 for event,method in [('onPressed','Sink'),('onReleased','Rise')]:
  prefix=f'{event}.m_PersistentCalls.m_Calls.Array.data[0].'
  d=prop(d,prefix+'m_Mode',1)
  d=prop(d,prefix+'m_Target',ref=newid)
  d=prop(d,prefix+'m_MethodName',method)
  d=prop(d,prefix+'m_TargetAssemblyTypeName','SinkingWall, Assembly-CSharp')
 return d
replace(1477165017,button)
stripped=f'''--- !u!114 &{newid} stripped
MonoBehaviour:
  m_CorrespondingSourceObject: {{fileID: {component}, guid: {wallguid}, type: 3}}
  m_PrefabInstance: {{fileID: 1160540145}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 0}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: 24dffb354039a454cbd58994a6ba3004, type: 3}}
  m_Name: 
  m_EditorClassIdentifier: Assembly-CSharp::SinkingWall
'''
anchor=get(1160540147);s=s.replace(anchor,anchor+stripped,1)
assert p.read_bytes()==raw,'Scene changed externally; abort'
p.write_bytes(s.replace('\n',nl).encode('utf-8'))
# Verify narrow changes relative to the user's current uncommitted scene, not HEAD.
def docs(text):return {m[1]:m[0] for m in re.finditer(r'^--- !u!\d+ &(\d+)[^\n]*\n.*?(?=^--- !u!|\Z)',text,re.M|re.S)}
a=docs(raw.decode('utf-8-sig').replace('\r\n','\n'));b=docs(s)
changed={k for k in a if a[k]!=b.get(k)}
assert changed=={'107693865','1160540145','1477165017'},changed
assert set(b)-set(a)=={newid}
assert 'SetActive' not in b['1477165017']
assert 'value: SinkingWall, Assembly-CSharp' in b['1477165017']
assert 'propertyPath: moveInSpiritWorld\n      value: 1' in b['1160540145']
assert 'propertyPath: visibleIn\n      value: 0' in b['107693865']
print('Verified: spirit-only visibility, reversible conveyor callbacks preserved, button Sink/Rise with valid scene component reference.')
print('Only 3 intended existing YAML documents changed; 1 stripped component reference added. Other user scene edits preserved.')
print('Wall height:',3.6875*.9689696,'; downward travel: 4.5; speed: 6; spirit motion enabled.')
