using System;
class DeathLocationRegression {
 enum DeathType { Fire, Fall }
 record struct Vector3(float x,float y,float z);
 class Transform { public Vector3 position; }
 class Scene { public string name="Stage01"; public GameObject[] roots;public GameObject[] GetRootGameObjects()=>roots; }
 class GameObject {public Scene scene;public StageViewController view;public T[] GetComponentsInChildren<T>()=>(T[])(object)new[]{view};}
 class StageViewController {public string CurrentSection;public bool ControlsPlayer(object p)=>true;}
 GameObject gameObject;Transform transform=new Transform();Vector3 respawn=new Vector3(0,0,0);
 Vector3 GetRespawnPosition()=>respawn;
    Vector3 GetShelllessSoulStartPosition(DeathType deathType)
    {
        if (gameObject.scene.name == "Stage01")
        {
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            foreach (StageViewController view in root.GetComponentsInChildren<StageViewController>())
            {
                if (view.ControlsPlayer(this) &&
                    (view.CurrentSection == "1-7" ||
                     (view.CurrentSection == "1-8" && deathType == DeathType.Fire)))
                    return transform.position;
            }
        }
        return GetRespawnPosition();
    }
 public static void Run(){
  var view=new StageViewController{CurrentSection="1-8"};
  var scene=new Scene();scene.roots=new[]{new GameObject{view=view}};
  var p=new DeathLocationRegression{gameObject=new GameObject{scene=scene}};p.transform.position=new Vector3(140,5,0);
  if(p.GetShelllessSoulStartPosition(DeathType.Fire)!=p.transform.position)throw new Exception("1-8 fire relocated spirit");
  if(p.GetShelllessSoulStartPosition(DeathType.Fall)!=p.respawn)throw new Exception("1-8 fall behavior changed");
  view.CurrentSection="1-7";if(p.GetShelllessSoulStartPosition(DeathType.Fire)!=p.transform.position)throw new Exception("1-7 regression");
  view.CurrentSection="1-6";if(p.GetShelllessSoulStartPosition(DeathType.Fire)!=p.respawn)throw new Exception("Other section changed");
  scene.name="Stage02";view.CurrentSection="1-8";if(p.GetShelllessSoulStartPosition(DeathType.Fire)!=p.respawn)throw new Exception("Other scene changed");
  Console.WriteLine("PASS: actual death-entry method preserves 1-8 Fire and 1-7 death positions; 1-8 falls and other sections/scenes unchanged.");
 }
}
