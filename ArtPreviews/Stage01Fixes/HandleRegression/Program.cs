using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine.Events;
namespace UnityEngine {
 public class MonoBehaviour { public GameObject gameObject = new GameObject(); }
 public class GameObject { public Scene scene = new Scene(); }
 public class Scene { public string name = "Stage01"; }
 public class AudioClip { public string name; }
 public static class Resources { public static T Load<T>(string path) where T:class => null; }
 [AttributeUsage(AttributeTargets.Field)] public class SerializeField:Attribute{}
 [AttributeUsage(AttributeTargets.Field)] public class HeaderAttribute:Attribute{public HeaderAttribute(string s){}}
 [AttributeUsage(AttributeTargets.Field)] public class TooltipAttribute:Attribute{public TooltipAttribute(string s){}}
 public static class Random{public static int Range(int a,int b)=>a;}
}
namespace UnityEngine.Events{public class UnityEvent{public Action callback;public void Invoke(){callback?.Invoke();}}}
public class LightsOutTile{public LightsOutBoard Board;public int Index;public bool IsOn;public void SetOn(bool b){IsOn=b;} public void SetOn(bool b,bool sound){IsOn=b;} public void ConfigureTransitionSounds(UnityEngine.AudioClip on,UnityEngine.AudioClip off){}}
public class Lever{public bool IsPulled;public void SetPulledWithoutEvents(bool b){IsPulled=b;} public void EnableLocalInteractionSound(){}}
public static class SHELLGimmickVFX{public static void InvokeWithPlatformReveal(UnityEvent e,object owner,object renderer){e?.Invoke();}}
public static class Flow { public static List<string> Events=new List<string>(); }
public static class SHELLSoundAuto {
 public static List<UnityEngine.AudioClip> Played=new List<UnityEngine.AudioClip>();
 public static void PlayEffect(UnityEngine.AudioClip clip){if(clip==null)return;Played.Add(clip);if(clip.name=="completion")Flow.Events.Add("completion");}
}
public static class SHELLSFX5AutoWiring { public static void SynchronizeLeverState(Lever lever){} }
public static class SHELLSFX8 { public static void PlayLeverOn(){} public static void PlayLeverOff(){} }
class Program {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 static void Put(object o,string f,object v)=>o.GetType().GetField(f,F).SetValue(o,v);
 static void Check(bool b,string m){if(!b)throw new Exception(m);}
 static void Main(){
  var board=new LightsOutBoard();var tiles=new List<LightsOutTile>();var levers=new List<Lever>();
  for(int i=0;i<8;i++){tiles.Add(new LightsOutTile());levers.Add(new Lever());}
  Put(board,"tiles",tiles);Put(board,"stateLevers",levers);Put(board,"goalAllOn",true);
  const string pattern="10011001";
  for(int selected=0;selected<8;selected++){
   board.ResetBoard();
   for(int i=0;i<8;i++)Check(tiles[i].IsOn==(pattern[i]=='1')&&levers[i].IsPulled==tiles[i].IsOn,"Initial positions mismatch");
   bool original=levers[selected].IsPulled;
   levers[selected].IsPulled=!original;board.Press(selected);
   for(int i=0;i<8;i++){
    bool expectedLight=(pattern[i]=='1')^(Math.Abs(i-selected)<=1);
    Check(tiles[i].IsOn==expectedLight,"Original neighboring light rule changed");
    Check(levers[i].IsPulled==(i==selected?!original:pattern[i]=='1'),"An untouched handle moved");
   }
   levers[selected].IsPulled=original;board.Press(selected);
   for(int i=0;i<8;i++)Check(tiles[i].IsOn==(pattern[i]=='1')&&levers[i].IsPulled==(pattern[i]=='1'),"Double operation did not restore state");
  }
  board.ResetBoard();Put(board,"solved",true);levers[1].IsPulled=true;board.Press(1);
  Check(!levers[1].IsPulled,"Locked board allowed handle change");
  for(int i=0;i<8;i++)Check(tiles[i].IsOn==(pattern[i]=='1'),"Locked board changed lights");
  board.ResetBoard();
  var complete=new UnityEngine.AudioClip{name="completion"};Put(board,"solvedSound",complete);
  int reveals=0;bool platformVisible=false;
  board.onSolved=new UnityEvent{callback=()=>{reveals++;platformVisible=true;Flow.Events.Add("reveal");}};
  int solution=-1;
  for(int mask=0;mask<256;mask++){
   bool[] candidate=new bool[8];for(int i=0;i<8;i++)candidate[i]=pattern[i]=='1';
   for(int i=0;i<8;i++)if((mask&(1<<i))!=0)for(int j=Math.Max(0,i-1);j<=Math.Min(7,i+1);j++)candidate[j]=!candidate[j];
   bool all=true;foreach(bool lit in candidate)all &= lit;if(all){solution=mask;break;}
  }
  Check(solution>=0,"Puzzle solution not found");
  Check(SHELLSoundAuto.Played.Count==0,"Completion played during reset");
  for(int i=0;i<8;i++)if((solution&(1<<i))!=0)board.Press(i);
  Check(board.IsSolved&&platformVisible&&reveals==1,"Solved did not reveal exactly once");
  Check(SHELLSoundAuto.Played.Count==1&&SHELLSoundAuto.Played[0]==complete,"Completion not played exactly once");
  Check(Flow.Events.Count==2&&Flow.Events[0]=="reveal"&&Flow.Events[1]=="completion","Completion not synchronized with reveal event");
  board.Press(0);board.Press(1);
  Check(reveals==1&&SHELLSoundAuto.Played.Count==1,"Repeated completion after solve");
  DeathLocationRegression.Run();
  Console.WriteLine("PASS: actual LightsOutBoard source tested: original initial pattern, all 8 ON/OFF operations and neighboring flame changes, untouched handle stability, reset and solved lock. Completion also verified absent at reset, once on solve immediately after reveal callback, and not repeated by later inputs. Unity input/rendering/audio output not exercised.");
 }
}
