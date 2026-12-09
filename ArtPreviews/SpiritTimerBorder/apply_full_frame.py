from pathlib import Path
import re,uuid,struct
p=Path('Assets/Prefabs/UI/GameHUD.prefab')
s=p.read_text(encoding='utf-8-sig'); before=s
asset=Path('Assets/Art/TitleScreen/ShellSoulTimerOuterNeon.png')
assert asset.exists() and struct.unpack('>II',asset.read_bytes()[16:24])==(1723,430)
guid=uuid.uuid4().hex
meta=Path('Assets/Art/TitleScreen/ShellSoulTimerFrame.png.meta').read_text()
meta=re.sub(r'(?m)^guid: .*','guid: '+guid,meta,count=1)
meta=meta.replace('spriteBorder: {x: 0, y: 0, z: 0, w: 0}','spriteBorder: {x: 400, y: 0, z: 128, w: 0}')
Path(str(asset)+'.meta').write_text(meta,encoding='utf-8')
def doc(text,id):
 m=re.search(r'^--- !u!\d+ &'+str(id)+r'\n.*?(?=^--- !u!|\Z)',text,re.M|re.S)
 assert m,id
 return m[0]
def edit(id,fn):
 global s
 old=doc(s,id); new=fn(old); assert new!=old,id; s=s.replace(old,new,1)
fill_ids=[1328069985852785941,5604634279440394286]
protected={i:doc(s,i) for i in fill_ids+[6884485012764976937]}
edit(2218463488776460796,lambda d:re.sub(r'(m_Sprite: \{fileID: 21300000, guid: )[a-f0-9]+',lambda m:m[1]+guid,d).replace('m_PixelsPerUnitMultiplier: 1.5','m_PixelsPerUnitMultiplier: 11.428571'))
edit(3317482227723353936,lambda d:d.replace('m_AnchoredPosition: {x: 0, y: 0}','m_AnchoredPosition: {x: 0, y: 5.2}'))
# The replacement frame already includes the original dark interior and flame.
for i in [8800000000000000321,8800000000000000331,8800000000000000431]:
 edit(i,lambda d:d.replace('m_IsActive: 1','m_IsActive: 0'))
for i,d in protected.items():assert doc(s,i)==d, i
p.write_bytes(s.replace('\n','\r\n').encode('utf-8'))
print('Applied full reference frame with cyan outer rim; original fill component, fill geometry, timer root unchanged.')
print('GUID',guid)
