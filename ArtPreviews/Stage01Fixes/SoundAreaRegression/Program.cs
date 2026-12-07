using System;
using System.Reflection;
namespace UnityEngine {
 public class MonoBehaviour{public T GetComponent<T>() where T:new()=>new T();}
 [AttributeUsage(AttributeTargets.Class)]public class RequireComponent:Attribute{public RequireComponent(Type t){}}
 [AttributeUsage(AttributeTargets.Field)]public class SerializeField:Attribute{}
 [AttributeUsage(AttributeTargets.Field)]public class RangeAttribute:Attribute{public RangeAttribute(float a,float b){}}
 public class AudioClip{} public class AudioSource{}
 public class GameObject{public bool activeInHierarchy=true;}
 public class Collider2D{public bool enabled=true;public GameObject gameObject=new GameObject();public PlayerController player;public T GetComponentInParent<T>() where T:class=>player as T;}
 public class BoxCollider2D:Collider2D{public bool isTrigger;}
}
public class PlayerController{public bool IsDead,IsSoul;}
static class SHELLSFX8{public static int Plays;public static void PlayAttached(object emitter,UnityEngine.AudioClip clip,float gain,ref UnityEngine.AudioSource source){if(clip!=null)Plays++;}}
class Program {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 static void Send(PlayerSoundArea a,string method,params object[] args)=>typeof(PlayerSoundArea).GetMethod(method,F).Invoke(a,args);
 static void Check(bool x,string m){if(!x)throw new Exception(m);}
 static void Main(){
  var area=new PlayerSoundArea();typeof(PlayerSoundArea).GetField("sound",F).SetValue(area,new UnityEngine.AudioClip());
  var p=new PlayerController();var a=new UnityEngine.Collider2D{player=p};var b=new UnityEngine.Collider2D{player=p};
  Send(area,"OnTriggerEnter2D",a);Send(area,"OnTriggerEnter2D",b);Check(SHELLSFX8.Plays==1,"Multi-collider duplicate");
  Send(area,"OnTriggerExit2D",a);Send(area,"OnTriggerExit2D",b);Send(area,"OnTriggerEnter2D",a);Check(SHELLSFX8.Plays==2,"Re-entry did not replay");
  Send(area,"OnTriggerEnter2D",new UnityEngine.Collider2D());Check(SHELLSFX8.Plays==2,"Non-player played sound");
  Send(area,"OnDisable");Send(area,"OnTriggerEnter2D",a);Check(SHELLSFX8.Plays==3,"Disable/re-enable left stale contacts");
  Send(area,"OnTriggerEnter2D",new UnityEngine.Collider2D{player=new PlayerController{IsDead=true}});Check(SHELLSFX8.Plays==3,"Dead body played cue");
  Send(area,"OnTriggerEnter2D",new UnityEngine.Collider2D{player=new PlayerController{IsDead=true,IsSoul=true}});Check(SHELLSFX8.Plays==4,"Spirit passage failed");
  Console.WriteLine("PASS actual PlayerSoundArea: entry once, full exit/re-entry replay, multi-collider deduplication, non-player/dead-body filtering, spirit passage and disable cleanup.");
 }
}
