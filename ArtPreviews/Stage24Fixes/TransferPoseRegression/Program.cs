
using System;
struct Vector2 {
 public float x,y; public Vector2(float x,float y){this.x=x;this.y=y;}
 public static Vector2 up=>new(0,1);
 public static Vector2 operator -(Vector2 a,Vector2 b)=>new(a.x-b.x,a.y-b.y);
 public static Vector2 operator *(Vector2 a,float b)=>new(a.x*b,a.y*b);
 public static implicit operator Vector3(Vector2 a)=>new(a.x,a.y,0);
}
struct Vector3 {
 public float x,y,z; public Vector3(float x,float y,float z=0){this.x=x;this.y=y;this.z=z;}
 public static Vector3 Scale(Vector3 a,Vector3 b)=>new(a.x*b.x,a.y*b.y,a.z*b.z);
 public static Vector3 operator +(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
 public static Vector3 operator -(Vector3 a,Vector3 b)=>new(a.x-b.x,a.y-b.y,a.z-b.z);
 public static Vector3 operator *(Vector3 a,float b)=>new(a.x*b,a.y*b,a.z*b);
}
struct Quaternion {
 public Vector3 eulerAngles=>new(0,0,a*180/MathF.PI);
 public float a; public Quaternion(float degrees){a=degrees*MathF.PI/180;}
 public static Quaternion Inverse(Quaternion q)=>new(){a=-q.a};
 public static Vector3 operator *(Quaternion q,Vector3 v)=>new(MathF.Cos(q.a)*v.x-MathF.Sin(q.a)*v.y,MathF.Sin(q.a)*v.x+MathF.Cos(q.a)*v.y,v.z);
 public static bool operator ==(Quaternion a,Quaternion b)=>MathF.Abs(a.a-b.a)<1e-6f;
 public static bool operator !=(Quaternion a,Quaternion b)=>!(a==b);
 public override bool Equals(object o)=>o is Quaternion q&&this==q;
 public override int GetHashCode()=>a.GetHashCode();
}
class Transform {public Vector3 lossyScale=new(1,1,1); public void SetPositionAndRotation(Vector3 p,Quaternion q){position=p;rotation=q;} public Vector3 position; public Quaternion rotation; public Vector3 up=>rotation*new Vector3(0,1);}
class BoxCollider2D {public Vector2 offset=new(.13f,-.07f); public Vector2 size=new(1.3f,.7f);}
static class Mathf {public static float Abs(float a)=>MathF.Abs(a);}
class Body {public float rotation,angularVelocity;}
class Belt {public bool HasSolidBody=false,ShellsIgnoreWalls=false;}
class Regression {
 Transform conveyorSeat=new(),transform=new(); Belt conveyor=new(); Body rb=new();
 Quaternion transferRotation; Vector3 staticSpikeContactOffset;
 bool IsConveyorPoseBlocked(Belt b,Vector3 p,Quaternion q,Vector3 sc)=>false;

 BoxCollider2D bodyCollider=new(); bool preserveTransferPose=true;
    Vector3 GetConveyorSeatPosition(Transform seat, Vector3 scale, Quaternion rotation)
    {
        if (bodyCollider == null)
            return seat.position;

        if (!preserveTransferPose && rotation == seat.rotation)
        {
            Vector2 underside = bodyCollider.offset - Vector2.up * (bodyCollider.size.y * 0.5f);
            return seat.position - rotation * Vector3.Scale(underside, scale);
        }

        // Support the collider against the spike in its outward direction while
        // retaining the shell's world-space pose, including around the rollers.
        Vector3 center = Vector3.Scale(bodyCollider.offset, scale);
        Vector3 halfSize = Vector3.Scale(bodyCollider.size, scale) * 0.5f;
        Vector3 normal = Quaternion.Inverse(rotation) * seat.up;
        float radius = Mathf.Abs(normal.x * halfSize.x) + Mathf.Abs(normal.y * halfSize.y);
        return seat.position + seat.up * radius - rotation * center;
    }

    bool TryFollowConveyorSeat()
    {
        Quaternion rotation = preserveTransferPose ? transferRotation : conveyorSeat.rotation;
        Vector3 scale = transform.lossyScale;
        Vector3 position = GetConveyorSeatPosition(conveyorSeat, scale, rotation);
        if (conveyor == null)
        {
            // Correct only height; follow spike movement without centering every shell.
            position.x = conveyorSeat.position.x + staticSpikeContactOffset.x;
            position.z = conveyorSeat.position.z + staticSpikeContactOffset.z;
        }
        if (conveyor != null && conveyor.HasSolidBody && !conveyor.ShellsIgnoreWalls && bodyCollider != null &&
            IsConveyorPoseBlocked(conveyor, position, rotation, scale))
            return false;

        transform.SetPositionAndRotation(position, rotation);
        if (preserveTransferPose)
        {
            rb.rotation = transferRotation.eulerAngles.z;
            rb.angularVelocity = 0f;
        }
        return true;
    }

 static void Main(){
  var r=new Regression();int cases=0;
  foreach(float angle in new[]{0f,45f,90f,135f,180f,225f,270f,315f})
  foreach(float pose in new[]{0f,23f})
  foreach(float mirror in new[]{1f,-1f}){
   var seat=new Transform{position=new(3,-2),rotation=new(angle)};
   var rotation=new Quaternion(pose);var scale=new Vector3(mirror*.8f,1.2f,1);
   var pos=r.GetConveyorSeatPosition(seat,scale,rotation);
   float min=float.PositiveInfinity;
   foreach(float x in new[]{-.5f,.5f})foreach(float y in new[]{-.5f,.5f}){
    Vector3 local=new(r.bodyCollider.offset.x+x*r.bodyCollider.size.x,r.bodyCollider.offset.y+y*r.bodyCollider.size.y);
    var corner=pos+rotation*Vector3.Scale(local,scale)-seat.position;
    min=MathF.Min(min,corner.x*seat.up.x+corner.y*seat.up.y);
   }
   if(MathF.Abs(min)>1e-5f)throw new Exception("Contact gap/penetration at "+angle);
   cases++;
  }
  // Execute the actual follow method over a full roller turn; pose never follows the seat angle.
  r.transferRotation=new Quaternion(23); r.preserveTransferPose=true;
  for(int angle=0;angle<=720;angle+=5){
   r.conveyorSeat.rotation=new Quaternion(angle);
   r.conveyorSeat.position=new Vector3(MathF.Cos(angle*MathF.PI/180),MathF.Sin(angle*MathF.PI/180));
   if(!r.TryFollowConveyorSeat())throw new Exception("Follow failed");
   if(r.transform.rotation!=r.transferRotation||MathF.Abs(r.rb.rotation-23)>1e-4||r.rb.angularVelocity!=0)throw new Exception("Pose rotated at "+angle);
  }
  Console.WriteLine("PASS: actual follow method retains world rotation over two full roller turns (145 steps).");
  // Ordinary attachments retain the previous underside anchor at all angles.
  r.preserveTransferPose=false;
  foreach(float angle in new[]{0f,90f,180f,270f}){
   var seat=new Transform{position=new(1,2),rotation=new(angle)};var scale=new Vector3(1,1,1);
   var actual=r.GetConveyorSeatPosition(seat,scale,seat.rotation);
   Vector2 underside=r.bodyCollider.offset-Vector2.up*(r.bodyCollider.size.y*.5f);
   var expected=seat.position-seat.rotation*Vector3.Scale(underside,scale);
   if(MathF.Abs(actual.x-expected.x)+MathF.Abs(actual.y-expected.y)>1e-5f)throw new Exception("Legacy anchor changed");
  }
  Console.WriteLine("PASS: "+cases+" transfer contact poses (underside/top/rollers, offsets, mirrored scale); 4 legacy anchors unchanged.");
 }
}
