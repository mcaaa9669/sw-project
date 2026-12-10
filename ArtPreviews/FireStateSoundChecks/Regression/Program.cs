using System;using System.Collections.Generic;
class AudioSource{}
class FireStateSound {public bool isActiveAndEnabled;public string ClipFor(bool a)=>a?"ON":"OFF";public float Volume=>.8f;}
static class SHELLSFX8 {public static List<string> calls=new();public static void PlayAttached(object emitter,string clip,float volume,ref AudioSource source){calls.Add(clip);}}
class BurnCheck {bool burning;
    internal bool TryBeginBurning()
    {
        if (burning) return false;
        burning = true;
        return true;
    }
}
class Program {
readonly Dictionary<FireStateSound,bool> states=new();readonly List<FireStateSound> flames=new();AudioSource audioSource;bool baselineCaptured;
    void LateUpdate()
    {
        // Start callbacks establish initial fire states silently, including initially OFF flames.
        foreach (FireStateSound flame in flames)
        {
            if (flame == null) { states.Remove(flame); continue; }
            bool active = flame.isActiveAndEnabled;
            bool changed = states[flame] != active;
            states[flame] = active;
            if (baselineCaptured && changed)
                SHELLSFX8.PlayAttached(this, flame.ClipFor(active), flame.Volume, ref audioSource);
        }
        baselineCaptured = true;
    }
static void Check(bool b){if(!b)throw new Exception("State audio regression failed");}
static void Main(){var p=new Program();var a=new FireStateSound{isActiveAndEnabled=true};var b=new FireStateSound{isActiveAndEnabled=false};p.flames.Add(a);p.flames.Add(b);p.states[a]=true;p.states[b]=false;
p.LateUpdate();Check(SHELLSFX8.calls.Count==0);b.isActiveAndEnabled=true;p.LateUpdate();Check(SHELLSFX8.calls.Count==1&&SHELLSFX8.calls[0]=="ON");
for(int i=0;i<100;i++)p.LateUpdate();Check(SHELLSFX8.calls.Count==1);b.isActiveAndEnabled=false;p.LateUpdate();Check(SHELLSFX8.calls.Count==2&&SHELLSFX8.calls[1]=="OFF");
a.isActiveAndEnabled=false;p.LateUpdate();Check(SHELLSFX8.calls.Count==3);var burn=new BurnCheck();Check(burn.TryBeginBurning());Check(!burn.TryBeginBurning());Check(!burn.TryBeginBurning());
Console.WriteLine("PASS: silent initial ON/OFF; first enable cue; first disable cue; no repeat while held; one burn per shell.");}}
