import re,pathlib,json
p=pathlib.Path('Assets/Scenes/Stages/Stage01.unity');s=p.read_text(encoding='utf-8')
def parse(s):return {int(re.match(r'--- !u!\d+ &(\d+)',d).group(1)):d for d in re.split(r'(?=^--- !u!)',s,flags=re.M) if d.startswith('--- !u!')}
docs=parse(s);roots={r['transform'] for r in json.loads(pathlib.Path('ArtPreviews/Stage01SpikePlatform_A/ExistingPlatformGeometry.json').read_text())};guid=re.search(r'guid: (\w+)',pathlib.Path('Assets/Prefabs/Gimmicks/Stage01SpikedStonePlatform.prefab.meta').read_text()).group(1)
parents={}
for k,d in docs.items():
 if not d.startswith('--- !u!4 '):continue
 m=re.search(r'm_Father: \{fileID: (\d+)\}',d)
 if m:parents[k]=int(m.group(1))
 else:
  m=re.search(r'm_PrefabInstance: \{fileID: (\d+)\}',d)
  if m:
   m=re.search(r'm_TransformParent: \{fileID: (\d+)\}',docs[int(m.group(1))]);parents[k]=int(m.group(1)) if m else 0

def under(t):
 seen=set()
 while t and t not in seen:
  if t in roots:return True
  seen.add(t);t=parents.get(t,0)
 return False
visuals=[]
for k,d in docs.items():
 if 'm_Name: Original A - Stone and Spikes' in d:visuals.append((k,[int(x) for x in re.findall(r'component: \{fileID: (\d+)\}',d)]))
assert len(visuals)==16
keep={cs[0] for _,cs in visuals};remove=set();instances=set()
for k,d in docs.items():
 if d.startswith('--- !u!1001 '):
  m=re.search(r'm_TransformParent: \{fileID: (\d+)\}',d)
  if m and under(int(m.group(1))):instances.add(k)
for k,d in docs.items():
 m=re.search(r'm_PrefabInstance: \{fileID: (\d+)\}',d)
 if k in instances or (m and int(m.group(1)) in instances):remove.add(k)
 if d.startswith('--- !u!1 ') and ' stripped\n' not in d:
  cs=[int(x) for x in re.findall(r'component: \{fileID: (\d+)\}',d)]
  if cs and cs[0] not in roots and cs[0] not in keep and under(cs[0]):remove.add(k);remove.update(cs)
new=[]
for i,(go,cs) in enumerate(visuals):
 tid=cs[0];t=docs[tid];pid=3296300000+i;props=[]
 for field in ['m_LocalPosition','m_LocalRotation','m_LocalScale']:
  for axis,val in re.findall(r'([xyzw]): ([^,}]+)',re.search(field+r': \{([^}]+)\}',t).group(1)):
   props.append(f'    - target: {{fileID: 400100, guid: {guid}, type: 3}}\n      propertyPath: {field}.{axis}\n      value: {val}\n      objectReference: {{fileID: 0}}\n')
 new.append(f'''--- !u!1001 &{pid}
PrefabInstance:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Modification:
    serializedVersion: 3
    m_TransformParent: {{fileID: {parents[tid]}}}
    m_Modifications:
'''+''.join(props)+f'''    m_RemovedComponents: []
    m_RemovedGameObjects: []
    m_AddedGameObjects: []
    m_AddedComponents: []
  m_SourcePrefab: {{fileID: 100100000, guid: {guid}, type: 3}}
--- !u!4 &{tid} stripped
Transform:
  m_CorrespondingSourceObject: {{fileID: 400100, guid: {guid}, type: 3}}
  m_PrefabInstance: {{fileID: {pid}}}
  m_PrefabAsset: {{fileID: 0}}
''');remove.add(go);remove.update(cs)
for rid in roots:
 d=docs[rid];children=[cs[0] for _,cs in visuals if parents[cs[0]]==rid]
 s=s.replace(d,re.sub(r'  m_Children:.*?(?=  m_Father:)','  m_Children:\n'+''.join(f'  - {{fileID: {x}}}\n' for x in children),d,flags=re.S),1)
for k in remove:s=s.replace(docs[k],'',1)
s=s.replace('--- !u!1660057539',''.join(new)+'--- !u!1660057539',1)
a=s.index('  - name: 1-5-clear\n');b=s.index('  - name: 1-6\n',a);s=s[:a]+s[a:b].replace('hudLabel: 1-5','hudLabel: 1-6')+s[b:]
d=docs[1216035497];n=re.sub(r'm_Offset: .*','m_Offset: {x: 0, y: 0}',d);n=re.sub(r'm_Size: .*','m_Size: {x: 1, y: 200}',n);s=s.replace(d,n,1)
remaining=parse(s)
for k in remove-set(remaining):assert not re.search(r'\{fileID: '+str(k)+r'\}',s),k
for r in roots:
 for tid in re.findall(r'  - \{fileID: (\d+)\}',remaining[r]):assert ' stripped\n' in remaining[int(tid)]
assert sum(d.startswith('--- !u!1001 &329630') for d in remaining.values())==16
with p.open('w',encoding='utf-8',newline='') as f:f.write(s)
print('PASS: 16 linked instances and no legacy child geometry; all removed IDs checked for dangling references.')
