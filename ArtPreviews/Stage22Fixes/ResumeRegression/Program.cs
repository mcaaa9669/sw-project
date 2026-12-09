using System;
class Vector3 {public float x,y,z; public Vector3(float y=0){this.y=y;}}
class Transform {public Vector3 position=new(),lossyScale=new(1);public PlayerController controller;public bool TryGetComponent(out PlayerController c){c=controller;return c!=null;}}
class GameObject {public bool active=true; public void SetActive(bool b){active=b;}}
class PixelWater {public float fill=1,BottomPos=0;public Vector3 size=new(10);public Transform transform=new();public int refreshes;public void Refresh(){refreshes++;}}
class AudioSource {public bool stopped;public void Stop(){stopped=true;}}
static class Mathf {public static float Clamp01(float f)=>Math.Clamp(f,0,1);}
static class Debug {public static void LogWarning(string s, object context=null){}}
class RespawnPoint {public Vector3 RespawnPosition=new();}
class PlayerController {public Action onRevive;public RespawnPoint checkpoint;public void Revive(Vector3 v){onRevive?.Invoke();}public void SetRespawnPoint(RespawnPoint p){checkpoint=p;}}
static class Physics2D {public static void SyncTransforms(){}}
static class SHELLSoundAuto {public static void PlayEffect(object clip){}}
class PoisonLower {
 public bool replaceOtherDrainStages;public PoisonLower[] siblings; public T[] GetComponents<T>()=>siblings as T[] ?? Array.Empty<T>();
    void SuspendOtherDrainStages()
    {
        foreach (PoisonLower other in GetComponents<PoisonLower>())
        {
            if (other == this || other.water != water) continue;
            other.lowering = false;
            other.holdUsed = false;
            other.holdRequested = false;
            other.targetFill = targetFill;
            other.restFill = targetFill;
            other.done = true;
            if (other.drainAudio != null) other.drainAudio.Stop();
        }
    }
 public bool drainCompletely; public object drainStartSound; public string name="drain";public float bubbleDelay;
 public PixelWater water=new();public Transform targetLevel=new();public float targetFill,restFill;public bool lowering=true,done,holdUsed=true,holdRequested=true,hideWhenEmpty=true;public AudioSource drainAudio=new();public GameObject gameObject=new();
 public T GetComponentInChildren<T>(bool include) where T:class=>water as T;
    public void RestoreDrainedState()
    {
        if (water == null) water = GetComponentInChildren<PixelWater>(true);
        if (water == null || (targetLevel == null && !drainCompletely)) return;
        float height = water.size.y * water.transform.lossyScale.y;
        if (height <= 0f) return;

        targetFill = drainCompletely ? 0f : Mathf.Clamp01((targetLevel.position.y - water.BottomPos) / height);
        water.fill = targetFill;
        water.Refresh();
        lowering = false;
        done = true;
        restFill = targetFill;
        holdUsed = false;
        holdRequested = false;
        if (drainAudio != null) drainAudio.Stop();
        if (hideWhenEmpty && targetFill <= 0f) gameObject.SetActive(false);
    }
    public void Lower()
    {
        if (done || lowering || water == null) return;

        if (targetLevel == null && !drainCompletely)
        {
            Debug.LogWarning($"[PoisonLower] {name}: Target Level이 비어 있습니다.");
            return;
        }

        // 독 바닥 ~ 목표 높이를 0~1 비율(fill)로 변환
        float height = water.size.y * water.transform.lossyScale.y;
        targetFill = drainCompletely ? 0f : Mathf.Clamp01((targetLevel.position.y - water.BottomPos) / height);
        if (replaceOtherDrainStages) SuspendOtherDrainStages();
        if (drainStartSound != null && targetFill < water.fill)
            SHELLSoundAuto.PlayEffect(drainStartSound);
        lowering = true;
        bubbleDelay = 0f;
    }
}
class View {public string name;public RespawnPoint saveEntry;public PoisonLower[] drainedOnResume;}
class Controller {public Transform player;public View[] views;public int selected=-1;void SetView(int i){selected=i;}
    private static void RestoreSavedSectionState(View view)
    {
        if (view.drainedOnResume == null) return;
        foreach (PoisonLower drain in view.drainedOnResume)
            if (drain != null) drain.RestoreDrainedState();
    }
    private bool TryStartSavedSection(string section)
    {
        if (player == null || views == null || !player.TryGetComponent(out PlayerController controller))
            return false;

        for (int index = 0; index < views.Length; index++)
        {
            View view = views[index];
            if (view.name != section || view.saveEntry == null)
                continue;

            RestoreSavedSectionState(view);
            Vector3 entry = view.saveEntry.RespawnPosition;
            entry.z = player.position.z;
            controller.Revive(entry);
            controller.SetRespawnPoint(view.saveEntry);
            Physics2D.SyncTransforms();
            SetView(index);
            return true;
        }

        Debug.LogWarning($"저장된 구간을 찾을 수 없어 기본 위치에서 시작합니다: {section}", this);
        return false;
    }
 public bool Run(string s)=>TryStartSavedSection(s);
}
class Program {
 static void Check(bool b,string msg){if(!b)throw new Exception(msg);}
 static void Main(){
  var drain=new PoisonLower();drain.targetLevel.position.y=2;
  var checkpoint=new RespawnPoint();var pc=new PlayerController();
  pc.onRevive=()=>Check(drain.done&&Math.Abs(drain.water.fill-.2f)<.0001,"Drain must finish BEFORE Revive");
  var c=new Controller{player=new Transform{controller=pc},views=new[]{new View{name="2-1",saveEntry=new RespawnPoint()},new View{name="2-2",saveEntry=checkpoint,drainedOnResume=new[]{drain}}}};
  Check(c.Run("2-2"),"Resume failed");Check(c.selected==1&&pc.checkpoint==checkpoint,"Wrong saved section");
  Check(!drain.lowering&&!drain.holdUsed&&!drain.holdRequested&&drain.drainAudio.stopped,"Restore state dirty");
  Check(drain.gameObject.active&&drain.water.refreshes==1,"Partial drain must retain safe lower pool");
  drain.targetLevel.position.y=-1;drain.RestoreDrainedState();Check(!drain.gameObject.active&&drain.water.fill==0,"Empty pool stays hazardous");
  var intact=new PoisonLower();c.player.controller=new PlayerController();Check(c.Run("2-1"),"2-1 resume failed");Check(intact.water.fill==1&&!intact.done,"Unrelated puzzle changed");
  var complete=new PoisonLower{drainCompletely=true,targetLevel=null,lowering=false};
  complete.Lower();Check(complete.lowering&&complete.targetFill==0,"Complete drain target is not zero");
  complete.RestoreDrainedState();Check(complete.done&&complete.water.fill==0&&!complete.gameObject.active,"Complete drain restoration failed");
  var first=new PoisonLower{lowering=false};first.targetLevel.position.y=4.13f;
  first.Lower();Check(first.lowering&&Math.Abs(first.targetFill-.413f)<.0001,"First drain should retain pit water");
  var final=new PoisonLower{water=first.water,drainCompletely=true,replaceOtherDrainStages=true,lowering=false,targetLevel=null};
  first.holdUsed=true;first.holdRequested=true;first.siblings=final.siblings=new[]{first,final};
  final.Lower();Check(final.lowering&&final.targetFill==0,"Final drain must reach zero even during first drain");
  Check(!first.lowering&&!first.holdUsed&&!first.holdRequested&&first.restFill==0&&first.done,"First stage can fight final drain/refill");
  first.Lower();Check(!first.lowering,"First lever must not restart partial drainage after final begins");
  Console.WriteLine("PASS: first stage retains pit water; final stage overrides in-flight first drain and held refill; no resurrection by first lever.");
  Console.WriteLine("PASS: complete-drain mode targets zero; old partial-drain and saved resume behavior retained.");
  Console.WriteLine("PASS: actual resume method drains before Revive; partial/empty water restoration; no drain on 2-1; checkpoint preserved.");
 }
}