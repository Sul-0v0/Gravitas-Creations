using System;
using UnityEngine;
namespace Solemn {
 partial class Machine {
  readonly SpriteRenderer[] scraps=new SpriteRenderer[21];
  readonly Sprite[] paperViews=new Sprite[3];
  bool paperTried;
  void BindPaper(){
   paperTried=true;
   try{
    var file=Assets.GetAnim("cycle_fx_kanim");
    if(file==null)throw new InvalidOperationException("cycle_fx_kanim unavailable");
    var build=file.GetData().build;
    var symbol=build.GetSymbol(new KAnimHashedString("confetti"));
    var atlas=build.GetTexture(0) as Texture2D;
    int[] ids={0,2,3};
    for(int k=0;k<ids.Length;k++){
     var f=symbol.GetFrame(ids[k]);
     var a=f.uvMin;var b=f.uvMax;
     var rect=Rect.MinMaxRect(Mathf.Round(Mathf.Min(a.x,b.x)*atlas.width),Mathf.Round(Mathf.Min(a.y,b.y)*atlas.height),
       Mathf.Round(Mathf.Max(a.x,b.x)*atlas.width),Mathf.Round(Mathf.Max(a.y,b.y)*atlas.height));
     if(rect.width<1||rect.height<1)throw new InvalidOperationException("empty confetti frame");
     // Only own the Sprite view. The game owns the underlying texture.
     paperViews[k]=Sprite.Create(atlas,rect,new Vector2(.5f,.5f),rect.width,0,SpriteMeshType.FullRect);
    }
    for(int i=0;i<scraps.Length;i++){
     var obj=new GameObject("cycle confetti");obj.layer=go.layer;
     obj.transform.SetParent(go.transform,false);
     var r=obj.AddComponent<SpriteRenderer>();r.enabled=false;
     r.sprite=paperViews[i%3];r.sortingLayerID=sr.sortingLayerID;r.sortingOrder=sr.sortingOrder+1;
     scraps[i]=r;
    }
    Debug.Log("[Solemn89] cycle_fx_kanim confetti 0,2,3 ready");
   }catch(Exception e){Debug.LogWarning("[Solemn89] cycle confetti: "+e);}
  }
  void StepPaper(int frame){
   if(frame<560||frame>664||(!paperTried&&frame==664))return;
   if(!paperTried)BindPaper();
   if(frame<616)return;
   for(int i=0;i<scraps.Length;i++){
    var r=scraps[i];if(r==null)continue;
    float u=(frame-615-i%4)/(float)(29+i*7%20);
    r.enabled=u>0&&u<1;if(!r.enabled)continue;
    int j=i%2==0?-1:1;
    float x=j*((9+(i*11+4)%27)*(1-(1-u)*(1-u)*(1-u))+1.7f*Mathf.Sin(u*7+i));
    float y=-(9+i*13%21)*4*u*(1-u)+5*u;
    float width=i<5?10.8f:3.9f;
    float flip=Mathf.Cos(9*u+i);
    float sx=width*Mathf.SmoothStep(1,0,(u-.72f)/.28f);
    float sy=width*(.23f+.77f*Mathf.Abs(flip))*Mathf.SmoothStep(1,0,(u-.76f)/.24f);
    var tr=r.transform;
    tr.localPosition=new Vector3(x-5,-30-y,-.0005f);
    tr.localRotation=Quaternion.Euler(0,0,-i*69-j*(i<5?194:378)*u);
    tr.localScale=new Vector3(sx,sy,1);
   }
  }
  void ReleasePaper(){
   foreach(var s in paperViews)if(s!=null)UnityEngine.Object.Destroy(s);
  }
 }
}


