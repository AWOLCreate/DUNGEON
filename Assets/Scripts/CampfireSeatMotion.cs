using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Three stops, prompt 5: how a player sits down at the fire, takes out the journal, writes in it, turns its page and
// gets up again. Nothing waits for it: the menu is open from the first frame and any key puts the player in the seat.
// Every machine plays this for itself from "sat down", "wrote" and "stood up".
public sealed partial class CampfireSeat
{
    public const float SitTime=.5f,Ready=1.05f,RiseTime=.48f;
    // Right thumb 1 2 3 and spread, index 1 2 3, middle 1 2 3: the three meet on the quill (found by SeatShot.Fingers).
    public static float[] Grip={1f,-1f,0f,-1f,-.8f,1f,-.25f,.1f,-.4f,-.35f};
    public static float Hold=.05f;         // from the nib up the shaft to the fingers
    float clock,risen;bool rising;Vector3 from,to;Quaternion turned;
    // How far each part is: the body on the log, the arms at the book, the book on the lap, its cover open, the hand from
    // the ink to the page. Getting up starts from wherever they are.
    float sit,arm,lay,open,pen,nod;
    readonly float[] left0=new float[5];float drop0;
    Vector3 rel=new(-.04f,.0f,.09f);
    public bool Busy=>seated;
    public bool Settled=>seated && !rising && clock>=Ready;
    public bool Rising=>rising;
    public bool Out {get;private set;}     // weapon put by, book in hand
    public float Drop {get;private set;}   // the view's arms, lowered out of the picture
    public int Version {get;private set;}  // the book has more or fewer parts than before
    public float Opened=>open;
    public int Turns {get;private set;}
    public int Lines {get;private set;}
    public void Write()=>Wrote++;          // a choice written down
    Quaternion Facing=>Seat.rotation*Quaternion.Euler(0,180,0);
    Vector3 SeatRoot=>new Vector3(Seat.position.x,stood.y,Seat.position.z)+Facing*new Vector3(0,0,.02f);

    static float S(float t,float a,float b){t=Mathf.Clamp01((t-a)/(b-a));return t*t*(3-2*t);}
    void Begin()
    {
        clock=0;rising=false;sit=arm=lay=open=pen=0;Drop=0;Out=false;heard=Wrote;
        inked.Clear();laid=laid2=null;turning=-1;owed=false;row=0;at=goal=0;next=Time.time+3;Row();
        if(GameSettings.ReducedMotion)clock=Ready;
        Count();
    }
    // In the seat with the book open, now.
    public void Settle(){if(seated && !rising){clock=Mathf.Max(clock,Ready);Count();}}
    // The book is shut and put away and the player gets up; Up is the same at once.
    public void Stand()
    {
        if(!seated || rising)return;
        if(GameSettings.ReducedMotion || clock<.06f){Up();return;}
        bool sat=Index>=0;
        to=Clear();from=transform.position;turned=transform.rotation;
        left0[0]=sit;left0[1]=arm;left0[2]=lay;left0[3]=open;left0[4]=pen;drop0=Drop;
        rising=true;risen=0;Index=-1;
        if(turning>=0)Land();
        if(sat)Moved?.Invoke(this,false);
    }
    void Count()
    {
        if(rising)
        {
            sit=left0[0]*(1-S(risen,.1f,RiseTime));arm=left0[1]*(1-S(risen,.12f,.4f));
            open=left0[3]*(1-S(risen,0,.17f));lay=left0[2]*(1-S(risen,.12f,.32f));pen=left0[4];
            bool down=risen>=.22f;
            Drop=down?1-S(risen,.22f,RiseTime):Mathf.Lerp(drop0,1,S(risen,0,.22f));
            Out=Out && !down;
            return;
        }
        sit=S(clock,0,SitTime);arm=S(clock,.12f,.5f);lay=S(clock,.2f,.55f);open=S(clock,.48f,.85f);pen=S(clock,.62f,1);
        Out=clock>=.14f;
        Drop=Out?1-S(clock,.14f,.55f):S(clock,0,.14f);
    }
    static bool Press()
    {
        var k=Keyboard.current;var m=Mouse.current;var g=Gamepad.current;
        return k!=null && k.anyKey.wasPressedThisFrame || m!=null && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame)
            || g!=null && (g.buttonSouth.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame || g.dpad.down.wasPressedThisFrame || g.dpad.up.wasPressedThisFrame);
    }
    StarterAssets.StarterAssetsInputs walk;
    // One frame on. False when the player is up and there is nothing more to pose.
    bool Pass()
    {
        float dt=Time.deltaTime;
        bool own=Own(me);
        if(rising)
        {
            risen+=dt;
            if(own && !walk)TryGetComponent(out walk);
            if(risen>=RiseTime || own && risen>.05f && (Press() || walk && walk.move.sqrMagnitude>.01f)){Up();return false;}
        }
        else
        {
            clock+=dt;
            if(own && clock>.1f && clock<Ready && Press())clock=Ready;
        }
        Count();
        if(!rising && clock>=Ready)Scribe(dt);
        return true;
    }
    void Move()
    {
        var root=SeatRoot;
        if(!rising){transform.SetPositionAndRotation(Vector3.Lerp(from,root,sit),Quaternion.Slerp(turned,Facing,sit));return;}
        float s=S(risen,.1f,RiseTime);
        transform.SetPositionAndRotation(Vector3.Lerp(from,to,s),turned);
    }

    // What the body's own animation had, to come from and go back to.
    readonly Dictionary<Transform,Quaternion> own=new();
    void Remember()
    {
        own.Clear();
        foreach(var l in arms)foreach(var t in new[]{l.a,l.b,l.c})own[t]=t.localRotation;
        foreach(var l in legs)foreach(var t in new[]{l.a,l.b,l.c})own[t]=t.localRotation;
    }
    void Ease(Limb l,float w)
    {
        if(w>=1)return;
        foreach(var t in new[]{l.a,l.b,l.c})t.localRotation=Quaternion.Slerp(own[t],t.localRotation,w);
    }

    // ---- the book ----------------------------------------------------------------------------------------------------
    void Desk(Vector3 lap,Quaternion lie,Vector3 o,Quaternion facing)
    {
        // From the left hip, shut, onto the lap; there the cover swings over.
        var belt=hips.position+facing*new Vector3(-.2f,.02f,.1f);var hung=facing*Quaternion.Euler(-75,0,70);
        book.SetPositionAndRotation(Vector3.Lerp(belt,lap,lay)+Vector3.up*Mathf.Sin(lay*Mathf.PI)*.05f,Quaternion.Slerp(hung,lie,lay));
        book.localScale=Vector3.one*Mathf.Lerp(.6f,1,Mathf.Clamp01(lay*2.5f));
        left.localRotation=Quaternion.Euler(0,0,-180*(1-open));
        if(page)page.gameObject.SetActive(open>.02f);
        if(laid)laid.gameObject.SetActive(open>.98f);
        book.gameObject.SetActive(lay>.03f && Out);
        quill.gameObject.SetActive(Out && (rising?risen<.05f:clock>.62f));
        if(turning>=0 && laid2)laid2.localRotation=Quaternion.Euler(0,0,180*S(turning,0,TurnTime));
    }
    Vector3 LeftHand(Vector3 lap,Quaternion lie)
    {
        // The hand that brings the book opens it: from the shut cover's edge over to the page it rests on.
        Vector3 rest=LeftWrist,shut=new(.02f,.075f,-.12f);
        var p=Vector3.Lerp(shut,rest,open)+Vector3.up*Mathf.Sin(open*Mathf.PI)*.09f;
        if(turning>=0){float t=Mathf.Sin(S(turning,0,TurnTime)*Mathf.PI);p+=new Vector3(-.05f,.09f,-.02f)*t;}
        var there=lap+lie*p;
        return lay>=1?there:Vector3.Lerp(book.position+book.rotation*shut,there,lay);
    }
    Vector3 RightHand(Vector3 lap,Quaternion lie)
    {
        var nib=new Vector3(X0+at,Page+lift,Z0-row*Step)+wag;aim=lap+lie*nib;
        var wrist=lap+lie*(nib+Shaft.normalized*Hold-rel);
        if(pen>=1)return wrist;
        // The quill comes out of the ink.
        var ink=pot.position+Vector3.up*.05f+lie*(Shaft.normalized*Hold-rel);
        return Vector3.Lerp(ink,wrist,pen)+Vector3.up*Mathf.Sin(pen*Mathf.PI)*.07f;
    }

    // ---- writing -----------------------------------------------------------------------------------------------------
    // The right page takes seven lines of a few words. A choice is one line, quickly; between choices a word now and then.
    public static float X0=.03f,Z0=.055f,Step=.0175f;
    public float Miss {get;private set;}   // how far the nib is from where it should be: an arm too short shows here
    const float Width=.108f,TurnTime=.42f;const int Rows=7;
    int row,heard;bool owed;Vector3 aim;float at,goal,pace,lift=.006f,next;Vector3 wag;
    readonly List<(float a,float b)> words=new();
    readonly List<Transform> inked=new();
    void Row()
    {
        words.Clear();float x=0;var dice=new System.Random(row*7919+Turns*31+Index*101+5);
        while(x<Width-.012f){float w=Mathf.Min(.012f+(float)dice.NextDouble()*.02f,Width-x);words.Add((x,x+w));x+=w+.005f;}
        inked.Clear();
    }
    void Scribe(float dt)
    {
        wag=Vector3.zero;nod=0;
        if(GameSettings.ReducedMotion){heard=Wrote;return;}
        if(turning>=0){turning+=dt;lift=Mathf.MoveTowards(lift,.03f,dt*.3f);if(turning>=TurnTime)Land();return;}
        if(heard!=Wrote){heard=Wrote;owed=true;}
        if(owed)
        {
            if(at>0 && !Line())return;
            owed=false;
            goal=Width;pace=Width/.5f;next=Time.time+4;Lines++;
        }
        else if(at>=goal && Time.time>next)
        {
            // A word or two, thought over.
            if(at>=Width-.001f && !Line())return;
            float to=Width;foreach(var w in words)if(w.b>at+.02f){to=w.b;break;}
            goal=to;pace=.075f;next=Time.time+Random.Range(2.5f,5.5f);
        }
        if(at<goal)
        {
            at=Mathf.Min(goal,at+pace*dt);
            bool on=false;foreach(var w in words)if(at>=w.a && at<=w.b)on=true;
            lift=Mathf.MoveTowards(lift,on?0:.004f,dt*.25f);
            wag=new Vector3(0,0,Mathf.Sin(at*620)*.0028f);
            Ink();
        }
        else lift=Mathf.MoveTowards(lift,.006f,dt*.05f);
    }
    // On to the next line, or to a new page when this one is full. False while the page turns.
    bool Line()
    {
        at=goal=0;row++;
        if(row<Rows){Row();return true;}
        Turn();return false;
    }
    static Material ink;
    static Mesh stroke;
    Transform Mark(Transform on,string name)
    {
        if(!stroke)
        {
            // Flat, a unit long from its left end, seen from above.
            stroke=new Mesh{name="Ink stroke",vertices=new[]{new Vector3(0,0,-.5f),new Vector3(0,0,.5f),new Vector3(1,0,.5f),new Vector3(1,0,-.5f)},
                normals=new[]{Vector3.up,Vector3.up,Vector3.up,Vector3.up},uv=new Vector2[4],triangles=new[]{0,1,2,0,2,3}};
        }
        if(!ink)foreach(var r in left.GetComponentsInChildren<Renderer>())foreach(var m in r.sharedMaterials)if(m && m.name.ToLowerInvariant().Contains("ash"))ink=m;
        var o=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        o.GetComponent<MeshFilter>().sharedMesh=stroke;var skin=o.GetComponent<MeshRenderer>();skin.sharedMaterial=ink;skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        o.transform.SetParent(on,false);Version++;
        return o.transform;
    }
    void Ink()
    {
        for(int i=0;i<words.Count && words[i].a<at;i++)
        {
            if(inked.Count<=i)inked.Add(Mark(page,"Ink"));
            var m=inked[i];if(!m)continue;
            var (a,b)=words[i];
            m.localPosition=new Vector3(X0+a,.0016f,Z0-row*Step-.001f);
            m.localScale=new Vector3(Mathf.Max(.001f,Mathf.Min(at,b)-a),1,.0022f);
        }
    }

    // ---- the page ----------------------------------------------------------------------------------------------------
    static readonly Vector3 Leaf=new(0,.0322f,0);
    float turning=-1;Transform laid,laid2;
    // A part that turns about the spine: 0 as modelled.
    Transform Hinge(string model,Vector3 at)
    {
        var h=new GameObject(model+" hinge").transform;h.SetParent(book,false);h.localPosition=at;
        CoreSet.Place(model,h);
        return h;
    }
    static void Leafed(HubMenu m,HubOption o){if(m && m.TryGetComponent<CampfireSeat>(out var s) && s.Index>=0)s.Turn();}
    public void Turn()
    {
        if(!Settled || turning>=0 || !page || GameSettings.ReducedMotion)return;
        Turns++;turning=0;laid2=page;
        // What will be read on the left when it has come over.
        var dice=new System.Random(Turns*97);
        for(int r=0;r<9;r++)
        {
            var m=Mark(laid2,"Ink back");
            m.localPosition=new Vector3(.142f,-.0006f,.09f-r*.021f);m.localRotation=Quaternion.Euler(0,0,180);
            m.localScale=new Vector3(.08f+(float)dice.NextDouble()*.04f,1,.0022f);
        }
        page=Hinge("JournalPage",Leaf);Version++;
        row=0;at=goal=0;Row();
    }
    void Land()
    {
        turning=-1;
        if(laid2)laid2.localRotation=Quaternion.Euler(0,0,180);
        if(laid)Destroy(laid.gameObject);
        laid=laid2;laid2=null;Version++;
    }
}
