using System;
namespace Solemn {
 // Time in source frames, 20 per simulation second. This extra clock never
 // advances the order, the toolpath, the character, or the sound sheet.
 internal struct ReelPose {
  internal readonly int Advance,Speed;
  internal bool Active { get { return Advance>0||Speed>0; } }
  internal ReelPose(double lead,double speed,bool braking){
   Advance=(int)Math.Round(lead*256);
   Speed=Advance==0&&!braking?0:(int)Math.Round(255*speed);
  }
  internal bool Same(ReelPose other){return Advance==other.Advance&&Speed==other.Speed;}
 }
 internal struct ReelMotion {
  internal const int First=129,Last=567;
  // At full speed, roll for about 0.8 revolutions over 1.5 s of sim time.
  const double BrakeFrames=30,Travel=BrakeFrames*.5;
  int prior;
  bool armed;
  double lead,rate,fraction;
  internal ReelPose Tick(int n,bool held,float dt){
   if(n<=First||n>=Last||n<prior){
    this=default(ReelMotion);
    return default(ReelPose);
   }
   if(!armed){
    // A stationary save contains no kinetic energy. Only arm after drive.
    if(!held){armed=true;prior=n;rate=1;}
    return default(ReelPose);
   }
   if(dt<=0f)return new ReelPose(lead,rate,held);
   if(held){
    if(rate>0){
     fraction+=20.0*dt;
     int steps=(int)(fraction+1e-6);
     fraction-=steps;
     double next=Math.Max(0,rate-steps/BrakeFrames);
     lead=Math.Min(Travel,lead+Travel*(rate*rate-next*next));
     rate=next;
    }
   }else{
    fraction=0;
    // Ease back into the drive. Consume the extra travel only as actual
    // machine frames advance, with no reverse turn on a short interruption.
    double lag=Math.Max(0,Math.Sqrt(lead/Travel)-(n-prior)/BrakeFrames);
    lead=Travel*lag*lag;
    rate=1-lag;
   }
   prior=n;
   return new ReelPose(lead,rate,held);
  }
 }
}
