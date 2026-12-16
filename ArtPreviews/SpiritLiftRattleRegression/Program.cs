using System;
struct Vector2{public float x,y;public Vector2(float x,float y){this.x=x;this.y=y;}public static Vector2 operator+(Vector2 a,Vector2 b)=>new(a.x+b.x,a.y+b.y);public static implicit operator Vector3(Vector2 a)=>new(a.x,a.y,0);}
struct Vector3{public Vector3(float x,float y,float z){}}
struct Bounds{public static bool Blocked;public Bounds(Vector3 a,Vector3 b){}public bool Intersects(Bounds b)=>Blocked;}
static class Time{public const float fixedDeltaTime=.02f;}
class Body{public Vector2 position;public void MovePosition(Vector2 p){position=p;}}
class Platform{public Vector2 StartPosition;public int Starts,Shakes;public void StartMoving(){Starts++;}public void StopMoving(){}public void MoveWhileRattling(Vector2 p){Shakes++;}}
class Drain{public bool IsDrained;}
class Device{public bool activeInHierarchy=true;}
class Blocker{public bool enabled=true;public Device gameObject=new();public Bounds bounds;}
class Harness{
enum State{Off,Rattling,Moving}State state=State.Rattling;
bool paused,rattleInSpiritWorld,pressureControlled=true,pressureHeld=true,rattleCuePlayed;
Vector2 pressureRattleCenter=new(4,5),checkOffset,checkSize=new(2,.5f);
Body rb=new();Platform platform=new();Drain requiredDrain=new();Blocker blockingSpiritBox=new();float rattleTimer;int sounds;
Vector2 RattleOffset()=>new(.1f,.1f);bool RockOnTop()=>Bounds.Blocked;void PlayActivationSound(){sounds++;}
    void UpdatePressure()
    {
        bool drainReady = requiredDrain == null || requiredDrain.IsDrained;
        bool boxBlocks = blockingSpiritBox != null && blockingSpiritBox.enabled &&
            blockingSpiritBox.gameObject.activeInHierarchy &&
            new Bounds((Vector3)(platform.StartPosition + checkOffset), new Vector3(checkSize.x, checkSize.y, 1f))
                .Intersects(blockingSpiritBox.bounds);

        if (drainReady && !boxBlocks)
        {
            // Spirit time remains stopped: only blocked feedback is allowed.
            if (paused)
            {
                ClearSpiritRattleVisual();
                rattleCuePlayed = false;
                return;
            }
            if (state != State.Moving)
            {
                if (state == State.Rattling)
                    rb.position = pressureRattleCenter;
                state = State.Moving;
                platform.StartMoving();
                PlayActivationSound();
            }
            return;
        }

        if (state == State.Moving)
        {
            platform.StopMoving();
            pressureRattleCenter = rb.position;
            state = State.Rattling;
            rattleTimer = 0f;
            rattleCuePlayed = false;
        }

        rattleTimer += Time.fixedDeltaTime;
        Vector2 offset = RattleOffset();
        if (paused && rattleInSpiritWorld)
            SetSpiritRattleVisual(offset);
        else
            platform.MoveWhileRattling(pressureRattleCenter + offset);
    }
    void FixedUpdate()
    {
        if (!paused) ClearSpiritRattleVisual();
        if (paused && !rattleInSpiritWorld) return;
        if (pressureControlled)
        {
            if (pressureHeld) UpdatePressure();
            return;
        }
        if (paused) return;
        if (state != State.Rattling) return;

        // 돌이 떨어졌으면 원위치로 맞춘 뒤 이동 시작
        if (!RockOnTop())
        {
            state = State.Moving;
            rb.position = platform.StartPosition;
            platform.StartMoving();
            PlayActivationSound();
            return;
        }

        rattleTimer += Time.fixedDeltaTime;
        Vector2 offset = RattleOffset();
        rb.MovePosition(platform.StartPosition + offset);
    }
static void Check(bool b,string n){if(!b)throw new Exception(n);Console.WriteLine("PASS "+n);}
bool visual; void SetSpiritRattleVisual(Vector2 offset){visual=true;} void ClearSpiritRattleVisual(){visual=false;}
public static void Main(){
var h=new Harness{paused=true,rattleInSpiritWorld=true};h.rb.position=new(4,5);Bounds.Blocked=true;h.FixedUpdate();Check(h.visual&&h.platform.Shakes==0&&h.platform.Starts==0&&h.rb.position.x==4&&h.rb.position.y==5,"spirit blocked uses visual only, rigidbody stationary");
h=new Harness{paused=true,rattleInSpiritWorld=true,visual=true};h.rb.position=new(8,9);h.requiredDrain.IsDrained=true;Bounds.Blocked=false;h.FixedUpdate();Check(!h.visual&&h.platform.Starts==0&&h.rb.position.x==8&&h.rb.position.y==9,"ready clears visual without moving frozen body");
h=new Harness{paused=true};Bounds.Blocked=true;h.FixedUpdate();Check(!h.visual&&h.platform.Shakes==0,"other lifts remain paused");
h=new Harness{visual=true};Bounds.Blocked=true;h.FixedUpdate();Check(!h.visual&&h.platform.Shakes==1,"real world retains original physical rattle");
h=new Harness();h.requiredDrain.IsDrained=true;Bounds.Blocked=false;h.FixedUpdate();Check(h.platform.Starts==1&&h.sounds==1,"real ready starts as before");
}
}
