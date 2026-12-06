using System;
struct Vector3 {public float x,y,z;public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}}
record struct Scene(string name);
enum FindObjectsSortMode {None}
class Obj {public Scene scene;}
class RespawnPoint {public Vector3 RespawnPosition;}
class PlayerController {public RespawnPoint current;public Transform transform;public void Revive(Vector3 p){transform.position=p;}public void SetRespawnPoint(RespawnPoint p){current=p;}}
class Transform {public Vector3 position;public PlayerController controller;public bool TryGetComponent(out PlayerController c){c=controller;return c!=null;}}
static class Physics2D {public static void SyncTransforms(){}}
static class Debug {public static void LogWarning(string s,object c){throw new Exception(s);}}
class GameSave {public string stage,section;}
static class SaveSession {public const string FirstStage="Stage01";static GameSave pendingResume;
    public static void PrepareStageEntry(string stage, string section)
    {
        pendingResume = string.IsNullOrEmpty(section) ? null : new GameSave { stage = stage, section = section };
    }
    public static string ConsumeResumeSection(string stage)
    {
        if (pendingResume == null || pendingResume.stage != stage)
            return null;

        string section = pendingResume.section;
        pendingResume = null;
        return section;
    }
}
class StageViewController {
 public class View {public string name;public RespawnPoint saveEntry;}
 public Transform player;public View[] views;public Obj gameObject=new Obj{scene=new Scene("Stage01")};public int currentView=-1;
 public string CurrentSaveSection=>currentView>=0&&views[currentView].saveEntry!=null?views[currentView].name:null;
 public string CurrentSection=>currentView>=0?views[currentView].name:null;
 void SetView(int index){currentView=index;}
    private bool TryStartSavedSection(string section)
    {
        if (player == null || views == null || !player.TryGetComponent(out PlayerController controller))
            return false;

        for (int index = 0; index < views.Length; index++)
        {
            View view = views[index];
            if (view.name != section || view.saveEntry == null)
                continue;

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
 public bool Resume(string s)=>TryStartSavedSection(s);
}
class PauseFixture {public static StageViewController[] controllers;
 static StageViewController[] FindObjectsByType<T>(FindObjectsSortMode mode)=>controllers;
    static string GetCurrentSection(Scene scene)
    {
        foreach (var view in FindObjectsByType<StageViewController>(FindObjectsSortMode.None))
        {
            if (view.gameObject.scene == scene && !string.IsNullOrEmpty(view.CurrentSaveSection))
                return view.CurrentSaveSection;
        }
        return null;
    }
 public static string Current(Scene s)=>GetCurrentSection(s);
}
class GameOverFixture {bool loading;string retryScene="Stage01",retrySection="1-2";public string loaded;
 void OpenScene(string s){loaded=s;}
    private void Retry()
    {
        if (loading)
            return;

        string scene = retryScene ?? SaveSession.FirstStage;
        SaveSession.PrepareStageEntry(scene, retrySection ?? "1-2");
        OpenScene(scene);
    }
 public void Run()=>Retry();}
class Program {
 static void Check(bool c,string why){if(!c)throw new Exception(why);}
 static StageViewController Make(){
  var p=new Transform{position=new Vector3(-4,0,0)};p.controller=new PlayerController{transform=p};
  return new StageViewController{player=p,views=new[]{
   new StageViewController.View{name="Intro"},
   new StageViewController.View{name="1-1",saveEntry=new RespawnPoint{RespawnPosition=new Vector3(-4,0,0)}},
   new StageViewController.View{name="1-2",saveEntry=new RespawnPoint{RespawnPosition=new Vector3(9,-1.35f,0)}}}};
 }
 static void Verify(StageViewController next,string requested){
  Check(requested=="1-2","Lost requested 1-2 section");Check(next.Resume(requested),"Resume failed");
  Check(next.CurrentSection=="1-2"&&Math.Abs(next.player.position.x-9)<.001&&Math.Abs(next.player.position.y+1.35)<.001,"Wrong section/position");
  Check(next.player.controller.current==next.views[2].saveEntry,"Wrong checkpoint retained");
 }
 static void Main(){
  var current=Make();current.currentView=2;PauseFixture.controllers=new[]{current};
  SaveSession.PrepareStageEntry("Stage01",PauseFixture.Current(new Scene("Stage01")));
  Verify(Make(),SaveSession.ConsumeResumeSection("Stage01"));
  Check(SaveSession.ConsumeResumeSection("Stage01")==null,"Resume not consumed once");
  var gameOver=new GameOverFixture();gameOver.Run();Check(gameOver.loaded=="Stage01","Wrong scene");
  Verify(Make(),SaveSession.ConsumeResumeSection("Stage01"));
  Console.WriteLine("PASS: existing Pause current-section selection, SaveSession prepare/consume, GameOver retry and saved-section startup methods resume 1-2 at (9,-1.35), not 1-1; correct checkpoint retained. No Assets modified; Unity UI/physics not exercised.");
 }
}
