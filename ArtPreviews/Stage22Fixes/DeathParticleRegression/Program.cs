using System;using System.Collections.Generic;
struct Vector3 {public float x,y,z;public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}public static Vector3 zero=>new(0,0,0);}
class Transform {public Transform parent;public Vector3 localPosition,scale=new(1,1,1);public Vector3 position{get=>parent==null?localPosition:parent.TransformPoint(localPosition);set{if(parent==null)localPosition=value;else localPosition=new((value.x-parent.position.x)/parent.scale.x,(value.y-parent.position.y)/parent.scale.y,(value.z-parent.position.z)/parent.scale.z);}}public Vector3 TransformPoint(Vector3 v)=>new(position.x+v.x*scale.x,position.y+v.y*scale.y,position.z+v.z*scale.z);}
class Scene {public string name;public GameObject root=new();public GameObject[] GetRootGameObjects()=>new[]{root};}
class GameObject {public Scene scene;public StageViewController view;public T[] GetComponentsInChildren<T>()=>new[]{view} as T[];}
class StageViewController {public string CurrentSection;public bool ControlsPlayer(Player p)=>true;}
enum DeathType{Fall,Fire}
class Player {public GameObject gameObject;public Transform transform=new();public Vector3 respawn=new(99,99,0);Vector3 GetRespawnPosition()=>respawn;
    Vector3 GetShelllessSoulStartPosition(DeathType deathType)
    {
        if (gameObject.scene.name is "Stage01" or "Stage02")
        {
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            foreach (StageViewController view in root.GetComponentsInChildren<StageViewController>())
            {
                if (view.ControlsPlayer(this) &&
                    ((gameObject.scene.name == "Stage01" &&
                      (view.CurrentSection == "1-7" ||
                       (view.CurrentSection == "1-8" && deathType == DeathType.Fire))) ||
                     (gameObject.scene.name == "Stage02" && view.CurrentSection == "2-2")))
                    return transform.position;
            }
        }
        return GetRespawnPosition();
    }
public Vector3 Run(DeathType d)=>GetShelllessSoulStartPosition(d);}
enum ParticleSystemSimulationSpace{Local,World}
class Emission {public bool enabled;public float rateOverTimeMultiplier;}
class Shape {public Vector3 position,scale;}
class MainModule {public ParticleSystemSimulationSpace simulationSpace=ParticleSystemSimulationSpace.World;}
class ParticleSystem {public Transform transform=new();public Emission emission=new();public Shape shape=new();public MainModule main=new();}
class ParticleConfig {public ParticleSystem particleSystem;public float emitMulPerUnit=1;}
class Water {public Transform transform=new();public Vector3 size=new(13,5,1);public float fill=1,surfaceParticleHeightOffset=.03f;public float TopPosLocal=>size.y*fill;public bool surfaceParticlesFollowWaterline,surfaceParticleEnabled=true,inWaterParticleEnabled=true;public List<ParticleConfig> surfaceParticleConfigs=new(),inWaterParticleConfigs=new();
        public void UpdateFx()
        {
            if (surfaceParticleConfigs != null)
            foreach ( ParticleConfig c in surfaceParticleConfigs )
            {
                if ( c == null) continue;
                if ( c.particleSystem == null) continue;

                var em = c.particleSystem.emission;
                em.enabled = surfaceParticleEnabled;
                em.rateOverTimeMultiplier = size.x * c.emitMulPerUnit;

                c.particleSystem.transform.localPosition = Vector3.zero;

                var sm = c.particleSystem.shape;
                if (surfaceParticlesFollowWaterline)
                {
                    // Follow the changing surface with the emitter, not just new particle births.
                    // Local simulation keeps existing bubbles on the same waterline during drainage.
                    c.particleSystem.transform.position = transform.TransformPoint(
                        new Vector3(0f, TopPosLocal + surfaceParticleHeightOffset, 0f));
                    var main = c.particleSystem.main;
                    main.simulationSpace = ParticleSystemSimulationSpace.Local;
                    sm.position = new Vector3(0f, 0f, 0.1f);
                }
                else
                    sm.position = new Vector3(0.0f, TopPosLocal, 0.1f);
                sm.scale = new Vector3(size.x, 0.05f, 0.05f);
            }

            if (inWaterParticleConfigs != null)
            foreach (ParticleConfig c in inWaterParticleConfigs )
            {
                if (c == null) continue;
                if (c.particleSystem == null) continue;

                var em = c.particleSystem.emission;
                em.enabled = inWaterParticleEnabled;
                em.rateOverTimeMultiplier = size.x * size.y * c.emitMulPerUnit;

                c.particleSystem.transform.localPosition = Vector3.zero;

                var sm = c.particleSystem.shape;
                sm.position = new Vector3(0.0f, size.y * 0.5f, -0.1f);
                sm.scale = new Vector3(size.x, size.y, 0.05f);
            }
        }
}
class Program {static void Check(bool b,string s){if(!b)throw new Exception(s);}static void Main(){
 foreach(var pair in new[]{("Stage02","2-2",DeathType.Fall,true),("Stage02","2-3",DeathType.Fall,false),("Stage01","1-7",DeathType.Fall,true),("Stage01","1-8",DeathType.Fire,true),("Stage01","1-8",DeathType.Fall,false)}){
 var scene=new Scene{name=pair.Item1};scene.root.view=new StageViewController{CurrentSection=pair.Item2};var p=new Player{gameObject=new GameObject{scene=scene}};p.transform.position=new(22,-30,0);var result=p.Run(pair.Item3);Check(result.x==(pair.Item4?22:99),"Death entry wrong: "+pair);}
 var w=new Water{surfaceParticlesFollowWaterline=true};w.transform.position=new(25,-17,0);w.transform.scale=new(1,.8697f,1);var ps=new ParticleSystem();ps.transform.parent=w.transform;w.surfaceParticleConfigs.Add(new ParticleConfig{particleSystem=ps});
 foreach(float fill in new[]{1f,.413f,0f}){w.fill=fill;w.UpdateFx();float expected=-17+(5*fill+.03f)*.8697f;Check(Math.Abs(ps.transform.position.y-expected)<.0001,"Emitter off surface");Check(ps.shape.position.y==0&&ps.main.simulationSpace==ParticleSystemSimulationSpace.Local,"Height added twice or particles detached");}
 w.surfaceParticlesFollowWaterline=false;w.fill=.5f;w.UpdateFx();Check(ps.transform.localPosition.y==0&&ps.shape.position.y==2.5f,"Other water legacy behavior changed");
 Console.WriteLine("PASS: 2-2 death position, other section behavior; surface full/partial/empty with non-unit scale; legacy water unchanged.");}}
