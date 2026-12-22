using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

// CastCheck.Evidence: the rows of sections 13 and 17-18 that had no trial of their own. Corners, moving creatures and
// a blocked hand (17); one weapon blow under Fire Infusion (13); the spell page and the ability-key line pictured (18);
// what can be told with the sound off, measured in pixels (18); light and sound of one cast (18); and one picture and
// one check of each way a spell is delivered: missile, beam, wedge, ground zone, self, summon.
public static partial class CastCheck
{
    public static void Evidence()=>Begin("evidence");

    // The player's view (and the bar, if asked) as pixels, for comparing two moments.
    // The bar is painted over a flat dark page, not over the view: what lies behind the slots (the floor, lit by a lamp or
    // a flash at the feet) is not the bar. With over set, it is painted over the view as the player sees it.
    static Color32[] View(bool bar,RectInt part,bool over=false)
    {
        const int W=1920,H=1080;
        var cam=p.playerCamera;
        var last=RenderTexture.active;var old=cam.targetTexture;
        var rt=RenderTexture.GetTemporary(W,H,24);
        var tex=new Texture2D(part.width,part.height,TextureFormat.RGB24,false);
        try
        {
            if(bar && !over){RenderTexture.active=rt;GL.Clear(true,true,new Color(.12f,.12f,.13f));}
            else{cam.targetTexture=rt;cam.Render();cam.targetTexture=old;}
            if(bar){HudPaint.Begin(rt);try{caster.Bar(W,H);}finally{HudPaint.End();}}
            RenderTexture.active=rt;
            tex.ReadPixels(new Rect(part.x,part.y,part.width,part.height),0,0);tex.Apply();
            return tex.GetPixels32();
        }
        finally{RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);}
    }
    // The share of pixels that differ by more than a little.
    static float Changed(Color32[] a,Color32[] b)
    {
        int n=0;
        for(int i=0;i<a.Length;i++)if(Mathf.Abs(a[i].r-b[i].r)+Mathf.Abs(a[i].g-b[i].g)+Mathf.Abs(a[i].b-b[i].b)>36)n++;
        return n/(float)a.Length;
    }
    // Where Bar() paints slot 1 to 4 on a 1920x1080 page (read from the bottom, as ReadPixels does).
    static readonly RectInt BarPart=new(760,40,400,150),WorldPart=new(0,200,1920,880);

    // The Skills & Magic page, painted with the panel's own words at the panel's own places (SkillsPanel.Library and
    // SkillsPanel.Controls), over the player's view. Text is set in the built-in font through HudPaint, not the game skin.
    static void Page(string name,AbilityDefinition s,bool controls)
    {
        const int W=1920,H=1080,X=518,Y=258;
        var cam=p.playerCamera;
        var last=RenderTexture.active;var old=cam.targetTexture;
        var rt=RenderTexture.GetTemporary(W,H,24);
        var tex=new Texture2D(884,564,TextureFormat.RGB24,false);
        var brass=new Color(.98f,.78f,.44f);var slate=new Color(.12f,.105f,.09f);var grey=new Color(.62f,.57f,.5f);
        HudPaint.Ink Title=new(){size=25,bold=true,color=brass},Label=new(){size=14,wrap=true,color=Color.white},Small=new(){size=12,wrap=true,color=brass},Dim=new(){size=14,wrap=true,color=grey};
        void Text(float x,float y,float w,float h,string t,HudPaint.Ink ink)
        {
            // The panel's labels hold their own line breaks; each is set as its own wrapped block.
            float line=ink.size*1.18f,at=y;
            foreach(var part in t.Split('\n')){HudPaint.Label(new Rect(X+x,Y+at,w,h),part,ink);at+=line*Mathf.Max(1,HudPaint.Lines(part,ink,w));}
        }
        void Fill(float x,float y,float w,float h,Color c)=>HudPaint.Box(new Rect(X+x,Y+y,w,h),c);
        void Button(float x,float y,float w,float h,string t,bool on=false){Fill(x,y,w,h,on?new Color(.3f,.24f,.14f):slate);HudPaint.Label(new Rect(X+x+8,Y+y+h*.5f-10,w-12,22),t,Label);}
        try
        {
            cam.targetTexture=rt;cam.Render();cam.targetTexture=old;
            HudPaint.Begin(rt);
            try
            {
                HudPaint.Box(new Rect(0,0,W,H),new Color(.012f,.01f,.008f,.78f));
                Fill(0,0,884,564,new Color(.06f,.052f,.045f));Fill(0,0,884,3,brass);
                Text(24,17,400,40,"Skills & Magic",Title);
                Button(763,19,96,32,"Close   [K]");
                if(controls)
                {
                    var rows=SkillsPanel.ControlRows();
                    for(int i=0;i<rows.GetLength(0);i++)
                    {
                        float y=62+i*22;
                        if(i%2==0)Fill(24,y,836,22,slate);
                        Text(36,y+1,330,22,rows[i,0],Label);Text(372,y+1,480,22,rows[i,1],Small);
                    }
                    float by=62+rows.GetLength(0)*22+8;
                    Text(36,by+6,150,22,"Ability keys",Label);
                    for(int i=0;i<CharacterSkills.Slots;i++)Button(190+i*120,by,112,32,$"{i+1}:  {AbilityBindings.Label(i)}");
                    Button(190+CharacterSkills.Slots*120,by,150,32,"Reset to 1 2 3 4");
                    Text(36,by+34,824,22,SkillsPanel.SlotLine(),Small);
                }
                else
                {
                    bool learned=CharacterSkills.Knows(s.id);
                    int on=Mathf.Max(0,Enumerable.Range(0,CharacterSkills.Slots).ToList().FindIndex(i=>CharacterSkills.Slot(i)==s.id));
                    Text(24,62,836,20,SkillsPanel.SlotsHelp,Small);
                    for(int i=0;i<CharacterSkills.Slots;i++){var a=AbilityLibrary.Get(CharacterSkills.Slot(i));Button(24+i*210,84,206,38,$"{AbilityBindings.Label(i)}   {a?.displayName??"Empty"}",i==on);}
                    var list=AbilityLibrary.All;int first=Mathf.Clamp(list.ToList().IndexOf(s)-5,0,Mathf.Max(0,list.Count-11));
                    for(int i=first;i<Mathf.Min(list.Count,first+11);i++)
                    {
                        var a=list[i];bool known=CharacterSkills.Knows(a.id);float y=134+(i-first)*34;
                        Button(24,y,340,30,a.displayName,a==s);
                        Text(194,y+5,90,22,a.School,known?Small:Dim);
                        Text(286,y+5,80,22,known?"Learned":a.unavailable!=null?"Unavailable":!a.lectern?"Shard":$"{a.price} g",known?Small:Dim);
                    }
                    Text(404,134,456,36,s.displayName,Title);
                    Text(404,170,456,22,SkillsPanel.SpellHead(s,learned),Small);
                    Text(404,196,456,64,CastRules.Describe(s),Label);
                    var sr=SkillsPanel.StatsRect;var br=SkillsPanel.BoundRect;
                    Text(sr.x,sr.y,sr.width,sr.height,SkillsPanel.SpellStats(s),Label);
                    Text(br.x,br.y,br.width,br.height,SkillsPanel.SpellBound(s,learned,learned?caster.Unusable(s):null),Small);
                    if(learned)Button(404,SkillsPanel.EquipY,456,38,SkillsPanel.EquipLine(s,on));
                }
            }
            finally{HudPaint.End();}
            RenderTexture.active=rt;
            tex.ReadPixels(new Rect(X,H-Y-564,884,564),0,0);tex.Apply();
            // Twice the size, so the 12-point lines are easy to read.
            const int k=2;
            var src=tex.GetPixels();var big=new Texture2D(884*k,564*k,TextureFormat.RGB24,false);var dst=new Color[884*k*564*k];
            for(int y=0;y<564*k;y++)for(int x=0;x<884*k;x++)dst[y*884*k+x]=src[(y/k)*884+x/k];
            big.SetPixels(dst);big.Apply();
            Directory.CreateDirectory(LookOut);
            File.WriteAllBytes(LookOut+name+".png",big.EncodeToPNG());
            Object.DestroyImmediate(big);
            Debug.Log("CAST data captured "+name);
        }
        finally{RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);}
    }
    static void MoveTo(MonsterBrain m,Vector3 at)
    {
        int i=pinned.FindIndex(x=>x.m==m);
        if(i>=0)pinned[i]=(m,at);
        m.transform.position=at;
    }
    static GameObject Wall(Vector3 centre,Vector3 size)
    {
        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Trial wall";
        wall.transform.position=home+centre;wall.transform.localScale=size;
        Physics.SyncTransforms();
        return wall;
    }

    static IEnumerator EvidenceRun()
    {
        foreach(var _ in Arm(StartingPreset.Knight))yield return null;
        Time.captureFramerate=60;
        hp.Invulnerable=true;
        foreach(var _ in Kit("Armory/ArmoryIronSword","Loadout/Staff"))yield return null;
        var fire=AbilityLibrary.Get("fireball");var bolt=AbilityLibrary.Get("arcane_bolt");var chain=AbilityLibrary.Get("chain_lightning");
        MonsterBrain A=null,B=null;

        // === 17: corners ==========================================================================================================
        CharacterSkills.Equip(0,"fireball",out _);
        {
            A=PinnedAt(new Vector3(0,0,8));B=PinnedAt(new Vector3(2.9f,0,8));foreach(var _ in Frames(4))yield return null;
            foreach(var _ in CastAt(fire,A.Center,null,A,B))yield return null;
            int openA=harm[0],openB=harm[1];
            // The fire the first burst lit is left to die, and two fresh creatures stand in, so only the burst is counted.
            Unpin();foreach(var _ in Seconds(6.5f))yield return null;
            A=PinnedAt(new Vector3(0,0,8));B=PinnedAt(new Vector3(2.9f,0,8));
            // A wall running away from the caster between the two: B is round the corner from where the missile bursts.
            var wall=Wall(new Vector3(1.5f,1.5f,8),new Vector3(.3f,4,5));
            foreach(var _ in Frames(4))yield return null;
            foreach(var _ in CastAt(fire,A.Center,"Evidence_Corner_Blast",A,B))yield return null;
            Ok(castDone && missile && openA>0 && openB>0 && harm[0]>0 && harm[1]==0,
                $"corner: in the open Fireball's burst on A reaches B 2.9 m beside it (A {openA}, B {openB}); with a wall's end between them the missile passes the corner 1.5 m from its path, bursts on A ({harm[0]}) and B round the corner takes {harm[1]}");
            Object.Destroy(wall);Unpin();
            // A creature half hidden by a corner, aimed at through the stone: it bursts on the corner.
            A=PinnedAt(new Vector3(0,0,8));
            wall=Wall(new Vector3(2.375f,1.5f,6),new Vector3(5.25f,4,.3f));
            foreach(var _ in Frames(4))yield return null;
            var before=Counts();
            foreach(var _ in CastAt(fire,A.Center,"Evidence_Corner_Hidden",A))yield return null;
            var d=Since(before);
            float burstZ=(caster.LastBurst.point-home).z;
            Ok(castDone && harm[0]==0 && burstZ<6 && burstZ>4.5f && d[6]==1 && Ends(d)==1,
                $"a creature half hidden by a corner 2 m in front of it, aimed at through the stone: the missile bursts on the corner ({burstZ:F1} m out, the wall's face is at 5.85 m) and the creature takes {harm[0]}; the cast is whole and billed once ({Show(d)})");
            Object.Destroy(wall);Unpin();
        }
        // === 17: a blocked hand ======================================================================================================
        {
            var behind=PinnedAt(new Vector3(0,0,1.9f));
            var wall=Wall(new Vector3(0,1.5f,.75f),new Vector3(8,4,.3f));
            foreach(var _ in Frames(4))yield return null;
            var lines=new List<string>();bool all=true;
            foreach(var a in new[]{fire,bolt})
            {
                CharacterSkills.Equip(0,a.id,out _);
                var before=Counts();float mana=combat.Mana;
                foreach(var _ in CastAt(a,behind.Center,a==fire?"Evidence_Muzzle_Blocked":null,behind))yield return null;
                var d=Since(before);
                int flying=Missiles();
                bool one=castDone && harm[0]==0 && flying==0 && d[6]==1 && d[2]==1 && d[4]==1 && Ends(d)==1;
                all&=one;
                lines.Add($"{a.displayName}: cast {castDone}, the creature behind the wall takes {harm[0]}, missiles left flying {flying}, committed {d[2]} billed {d[4]} completed {d[6]}");
            }
            Ok(all,$"a wall 0.6 m in front of the hand (creature 1.9 m away behind it): nothing leaves through the stone. {string.Join("; ",lines)}");
            Object.Destroy(wall);Unpin();
        }
        // === 17: moving creatures ==================================================================================================
        {
            CharacterSkills.Equip(0,"arcane_bolt",out _);
            A=PinnedAt(new Vector3(0,0,8));foreach(var _ in Frames(4))yield return null;
            foreach(var _ in CastAt(bolt,A.Center,null,A))yield return null;
            float still=bolt.castTime+flight;int stillHarm=harm[0];
            const float pace=3;
            // One shot at a creature that keeps walking; `when` says on which frame the key goes down.
            int got=0;int[] dd=null;float pressedAt=0;
            IEnumerable Shoot(Vector3 from,Vector3 step,System.Func<Vector3,bool> when,AbilityDefinition a)
            {
                Home();MoveTo(A,home+from);
                foreach(var _ in Seconds(.5f))yield return null;
                Face(home+new Vector3(0,A.Center.y-home.y,8));Fresh();foreach(var _ in Ready())yield return null;
                var before=Counts();int life=A.Life.CurrentHealth;
                var at=from;bool pressed=false;
                for(float end=Time.time+8;Time.time<end;)
                {
                    at+=step*Time.deltaTime;MoveTo(A,home+at);
                    if(!pressed && when(at)){pressed=true;pressedAt=at.x;AbilityBindings.SimPress(0);yield return null;AbilityBindings.SimRelease(0);end=Mathf.Min(end,Time.time+a.castTime+1.6f);continue;}
                    yield return null;
                }
                foreach(var _ in Settle())yield return null;
                got=life-A.Life.CurrentHealth;dd=Since(before);
            }
            // Walking straight at the caster.
            foreach(var _ in Shoot(new Vector3(0,-.14f,14),new Vector3(0,0,-pace),at=>at.z<=11,bolt))yield return null;
            int coming=got;var dComing=dd;
            // Crossing the line of fire at 8 m: shot as it reaches the line, and shot ahead of it.
            foreach(var _ in Shoot(new Vector3(-6,-.14f,8),new Vector3(pace,0,0),at=>at.x>=0,bolt))yield return null;
            int late=got;var dLate=dd;
            foreach(var _ in Shoot(new Vector3(-6,-.14f,8),new Vector3(pace,0,0),at=>at.x>=-pace*still,bolt))yield return null;
            int led=got;var dLed=dd;float ledAt=pressedAt;
            CharacterSkills.Equip(0,"chain_lightning",out _);
            foreach(var _ in Shoot(new Vector3(-6,-.14f,8),new Vector3(pace,0,0),at=>at.x>=-pace*chain.castTime,chain))yield return null;
            int beam=got;var dBeam=dd;
            bool whole=new[]{dComing,dLate,dLed,dBeam}.All(d=>d[0]==1 && d[4]==1 && Ends(d)==1 && d[6]==1);
            Ok(stillHarm>0 && coming>0 && led>0 && late==0 && beam>0 && whole,
                $"moving creatures ({pace} m/s; Arcane Bolt takes {still:F2} s from the press to a still creature at 8 m): walking at the caster it is hit ({coming}); crossing at 8 m, a bolt pressed as it reaches the line passes behind it ({late}, no harm from a miss) and one pressed {-ledAt:F1} m early meets it ({led}); Chain Lightning pressed its wind-up early strikes it on the line ({beam}); every one of the four is one request, billed once, completed");
            Unpin();
        }
        // === 13: one weapon blow under Fire Infusion ===============================================================================
        {
            var infuse=AbilityLibrary.Get("fire_infusion");
            CharacterSkills.Equip(0,"fire_infusion",out _);
            A=PinnedAt(new Vector3(0,0,1.6f));foreach(var _ in Frames(4))yield return null;
            Face(A.Center);
            var blows=new List<int>();
            void Landed(Health h,int amount)=>blows.Add(amount);
            combat.Hit+=Landed;
            var hits=new List<string>();
            A.Life.Impact+=hit=>hits.Add(hit.id+" "+hit.damage);
            // One attack input; what the creature lost by it.
            int lost=0;float manaIn=0;int casts=0;
            IEnumerable Swing()
            {
                Home();Face(A.Center);
                foreach(var _ in Ready())yield return null;
                foreach(var _ in Seconds(1.2f))yield return null;
                blows.Clear();hits.Clear();int life=A.Life.CurrentHealth;float mana=combat.Mana;int c=caster.Casts;
                combat.Request(false);
                for(float end=Time.time+2.5f;Time.time<end && (combat.Attack!=null || blows.Count==0);)yield return null;
                // Burning goes on afterwards; it is the status the spell paid for, counted apart.
                foreach(var _ in Frames(3))yield return null;
                lost=life-A.Life.CurrentHealth;manaIn=mana-combat.Mana;casts=caster.Casts-c;
                Debug.Log($"CAST data swing: weapon blow(s) {string.Join(",",blows)}, every hit on the creature [{string.Join("; ",hits)}], it lost {lost}, infused {caster.Infused}, burning {(StatusBearer.Of(A,false)?.Has(StatusKind.Burning)??false)}");
            }
            foreach(var _ in Swing())yield return null;
            int plain=lost,plainBlows=blows.Count;
            Fresh();foreach(var _ in Ready())yield return null;
            var before=Counts();float pool=combat.Mana;
            foreach(var _ in Tap(0))yield return null;
            foreach(var _ in Settle())yield return null;
            var d=Since(before);float paid=pool-combat.Mana;
            bool lit=caster.Infused;
            foreach(var _ in Swing())yield return null;
            int burning=lost,burningBlows=blows.Count;string burningHits=string.Join("; ",hits);int spellHits=hits.Count(h=>h.StartsWith("fire_infusion"));int spellHarm=hits.Where(h=>h.StartsWith("fire_infusion")).Sum(h=>int.Parse(h.Split(' ')[1]));int weaponHarm=burning-spellHarm;
            combat.Hit-=Landed;
            int extra=burning-plain;
            float allowed=infuse.amount*1.6f+6;
            Ok(d[6]==1 && d[4]==1 && Mathf.Abs(paid-caster.Cost(infuse))<.6f && lit && plainBlows==1 && burningBlows==1 && manaIn<.01f && casts==0 && spellHits==1 && hits.Count==2 && spellHarm>0 && spellHarm<=allowed && spellHarm<fire.amount,
                $"Fire Infusion is paid for once when it is cast ({paid:0.#} mana, billed {d[4]}); after that one attack input is one weapon blow ({burningBlows}, as without it: {plainBlows}) that costs no mana ({manaIn:0.#}) and casts nothing ({casts}): every hit on the creature in the infused swing: {burningHits}. The weapon's own blow is {weaponHarm} ({plain} in the swing before the spell; it varies with where the edge lands) and the fire adds {spellHarm}, once (a Fireball is {fire.amount}): not a second full spell hit");
            Unpin();
            foreach(var _ in Seconds(.5f))yield return null;
        }
        // === 18: the spell page and the ability keys, pictured =====================================================================
        {
            var ids=new[]{"power_strike","soul_drain","mage_light","fireball"};
            for(int i=0;i<4;i++)CharacterSkills.Equip(i,ids[i],out _);
            yield return null;
            var modes=new List<string>();bool right=true;
            foreach(var id in ids)
            {
                var a=AbilityLibrary.Get(id);
                Page("Evidence_Spellbook_"+CastRules.Mode(a)+"_"+a.displayName.Replace(" ","").Replace("'",""),a,false);
                string head=SkillsPanel.SpellHead(a,true),bound=SkillsPanel.SpellBound(a,true,caster.Unusable(a));
                int slot=System.Array.IndexOf(ids,id);
                bool one=head.Contains(CastRules.Mode(a).ToString()) && bound.StartsWith($"On key {AbilityBindings.Label(slot)} (gamepad {AbilityBindings.PadNames[slot]})") && bound.Contains(CastRules.Mode(a)+":");
                right&=one;modes.Add($"{a.displayName}: '{head}' / '{bound.Replace("\n"," / ")}'");
            }
            Page("Evidence_Controls",null,true);
            string line=SkillsPanel.SlotLine();
            // The words follow a rebinding.
            InputBegin();
            bool ok=AbilityBindings.Rebind(3,KeyCode.Semicolon,out _);
            string moved=SkillsPanel.SpellBound(fire,true,null).Split('\n')[0],line2=SkillsPanel.SlotLine();
            Page("Evidence_Spellbook_Rebound_Fireball",fire,false);
            InputEnd();
            Ok(right && CastRules.Mode(AbilityLibrary.Get(ids[0]))==CastMode.Charge && CastRules.Mode(AbilityLibrary.Get(ids[1]))==CastMode.Hold && CastRules.Mode(AbilityLibrary.Get(ids[2]))==CastMode.Toggle && CastRules.Mode(fire)==CastMode.Press,
                $"the spell page names the mode and the bound control of each: {string.Join("; ",modes)}");
            Ok(line.Contains("1: Power Strike (Charge)") && line.Contains("2: Soul Drain (Hold)") && line.Contains("3: Mage's Light (Toggle)") && line.Contains("4: Fireball (Press)") && ok && moved.StartsWith("On key Semicolon") && line2.Contains("Semicolon: Fireball (Press)"),
                $"the controls page's ability line: '{line}'; after slot 4 is rebound to ; the spell page says '{moved}' and the line '{line2}'");
            Layout();
        }
        // === 18: told apart with the sound off ======================================================================================
        {
            var ids=new[]{"fireball","soul_drain","mage_light","power_strike"};
            for(int i=0;i<4;i++)CharacterSkills.Equip(i,ids[i],out _);
            var lamp=AbilityLibrary.Get("mage_light");
            Unpin();A=PinnedAt(new Vector3(0,0,7));foreach(var _ in Frames(4))yield return null;
            Home();Face(A.Center);Fresh();foreach(var _ in Ready())yield return null;
            foreach(var _ in Seconds(1))yield return null;
            var bar0=View(true,BarPart);var world0=View(false,WorldPart);
            var steady=Changed(bar0,View(true,BarPart));
            var share=new Dictionary<string,float>();
            // Wind-up.
            AbilityBindings.SimPress(0);yield return null;AbilityBindings.SimRelease(0);
            foreach(var _ in Seconds(fire.castTime*.5f))yield return null;
            share["wind-up"]=Changed(bar0,View(true,BarPart));
            float handGlow=Changed(world0,View(false,WorldPart));
            // The missile in the air, the burst, then the cooldown.
            for(float end=Time.time+2;Time.time<end && caster.Pending!=null;)yield return null;
            foreach(var _ in Frames(6))yield return null;
            float inAir=Changed(world0,View(false,WorldPart));
            float burst=0;
            for(float end=Time.time+1.2f;Time.time<end;){yield return null;burst=Mathf.Max(burst,Changed(world0,View(false,WorldPart)));}
            foreach(var _ in Settle())yield return null;
            share["cooldown"]=Changed(bar0,View(true,BarPart));
            // A press that is refused on cooldown: the slot pulses.
            foreach(var _ in Seconds(.6f))yield return null;
            var cool=View(true,BarPart);
            AbilityBindings.SimPress(0);yield return null;AbilityBindings.SimRelease(0);
            float pulse=0;
            for(int i=0;i<12;i++){yield return null;pulse=Mathf.Max(pulse,Changed(cool,View(true,BarPart)));}
            share["refused press (against the cooldown look)"]=pulse;
            // The red pulse of a refusal runs on real time (0.3 s), and a trial runs game time faster than that: it is let fade
            // out here, or it is still on slot 1 in the looks that follow on a fast run and gone on a slow one.
            float pulseLeft=0;
            for(float until=Time.unscaledTime+.45f;Time.unscaledTime<until;)yield return null;
            pulseLeft=Changed(cool,View(true,BarPart));
            // Not enough mana.
            foreach(var _ in Settle())yield return null;
            caster.ResetCooldowns();SetMana(2);foreach(var _ in Frames(3))yield return null;
            share["not enough mana"]=Changed(bar0,View(true,BarPart));
            Fresh();
            // Silenced.
            StatusBearer.Apply(caster,StatusKind.Silenced);foreach(var _ in Frames(3))yield return null;
            share["silenced"]=Changed(bar0,View(true,BarPart));
            StatusBearer.Cleanse(caster);foreach(var _ in Frames(3))yield return null;
            // A toggle lit.
            Fresh();foreach(var _ in Ready())yield return null;
            foreach(var _ in Tap(2))yield return null;
            for(float end=Time.time+2;Time.time<end && !caster.Sustaining(lamp);)yield return null;
            foreach(var _ in Seconds(.6f))yield return null;
            share["toggle lit"]=Changed(bar0,View(true,BarPart));
            Shot("Evidence_Toggle_Lit",true,true);
            float lampLight=Changed(world0,View(false,WorldPart));
            foreach(var _ in Ready())yield return null;
            foreach(var _ in Tap(2))yield return null;
            foreach(var _ in Seconds(.5f))yield return null;
            // A channel.
            Fresh();foreach(var _ in Ready())yield return null;
            AbilityBindings.SimPress(1);
            for(float end=Time.time+2;Time.time<end && caster.Stage!=CastStage.Sustained;)yield return null;
            foreach(var _ in Seconds(.4f))yield return null;
            share["channel held"]=Changed(bar0,View(true,BarPart));
            float tether=Changed(world0,View(false,WorldPart));
            AbilityBindings.SimRelease(1);
            foreach(var _ in Settle())yield return null;
            // No target for the channel: refused, and marked.
            Unpin();foreach(var _ in Frames(4))yield return null;
            Fresh();foreach(var _ in Ready())yield return null;
            foreach(var _ in Seconds(.6f))yield return null;
            var calm=View(true,BarPart);
            var before=Counts();float mana=combat.Mana;
            AbilityBindings.SimPress(1);yield return null;AbilityBindings.SimRelease(1);
            float noTarget=0;bool shot=false;
            for(int i=0;i<12;i++){yield return null;float c=Changed(calm,View(true,BarPart));if(c>noTarget)noTarget=c;if(i==3 && !shot){Shot("14_no_target",true);shot=true;}}
            foreach(var _ in Settle())yield return null;
            var d=Since(before);string why=Why;
            share["no target (against the ready look)"]=noTarget;
            Ok(steady<.002f && share.Values.All(v=>v>.005f) && share["toggle lit"]<.02f && handGlow>.002f && inAir>.002f && burst>.03f,
                $"with no sound at all, each state of a slot shows in the bar's own pixels (share of the 400x150 bar area, painted over a flat page, that differs from the ready bar; two pictures of the ready bar differ by {steady:P1}): {string.Join(", ",share.Select(kv=>$"{kv.Key} {kv.Value:P1}"))}; and in the view itself: gathering in the hand {handGlow:P1}, missile in the air {inAir:P1}, the burst at its widest {burst:P1}, Mage's Light lit {lampLight:P1}, Soul Drain's tether {tether:P1}. The red pulse of the refused press is gone before the next look ({pulseLeft:P1} of the bar still differs from the cooldown look, the count having moved on): left on slot 1, as it was on a fast run, it made 'toggle lit' read 5.9 % where a slow run read 1.0 %");
            Ok(d[7]==1 && d[4]==0 && Mathf.Approximately(mana,combat.Mana) && noTarget>.01f && why.Length>0,
                $"Soul Drain with nothing to aim at: refused unpaid (rejected {d[7]}, billed {d[4]}), the trace says '{why}', and the slot shows it ({noTarget:P1} of the bar changes on the press)");
        }
        // === 18: light and sound of one cast =======================================================================================
        {
            CharacterSkills.Equip(0,"fireball",out _);
            Unpin();A=PinnedAt(new Vector3(0,0,8));foreach(var _ in Frames(4))yield return null;
            Home();Face(A.Center);Fresh();foreach(var _ in Ready())yield return null;
            foreach(var _ in Seconds(2.5f))yield return null;
            Light[] Lights()=>Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l=>l.enabled && l.gameObject.activeInHierarchy).ToArray();
            var standing=new HashSet<Light>(Lights());
            cues.Clear();
            var seenLights=new Dictionary<Light,(string name,float range,float first,float last)>();
            float t0=Time.time;
            AbilityBindings.SimPress(0);yield return null;AbilityBindings.SimRelease(0);
            for(float end=Time.time+6;Time.time<end;)
            {
                yield return null;
                foreach(var l in Lights())if(!standing.Contains(l))seenLights[l]=(l.name,l.range,seenLights.TryGetValue(l,out var s)?s.first:Time.time-t0,Time.time-t0);
            }
            int left=Lights().Count(l=>!standing.Contains(l));
            var heardNow=cues.ToList();
            float widest=seenLights.Count>0?seenLights.Values.Max(v=>v.range):0,longest=seenLights.Count>0?seenLights.Values.Max(v=>v.last-v.first):0;
            Ok(seenLights.Count>0 && widest<=12 && left==0 && heardNow.Count>=2 && heardNow.Count<=4,
                $"one Fireball: {seenLights.Count} light(s) of its own ({string.Join(", ",seenLights.Values.Select(v=>$"{v.name} range {v.range:0.#} m, {v.first:F2}-{v.last:F2} s"))}), none reaching past {widest:0.#} m, none left 6 s later ({left}); {heardNow.Count} sound cue(s): {string.Join(", ",heardNow)}");
            Unpin();
        }
        // === The ways a spell is delivered, one picture and one check each ============================================================
        {
            // Missile.
            CharacterSkills.Equip(0,"arcane_bolt",out _);
            A=PinnedAt(new Vector3(0,0,7));foreach(var _ in Frames(4))yield return null;
            foreach(var _ in CastAt(bolt,A.Center,"Style_1_Projectile_ArcaneBolt",A))yield return null;
            Ok(castDone && missile && harm[0]>0,$"style, projectile (Arcane Bolt): a missile leaves the hand and hurts what it meets ({harm[0]}) after {flight:F2} s");
            // Beam.
            CharacterSkills.Equip(0,"chain_lightning",out _);
            foreach(var _ in CastAt(chain,A.Center,"Style_2_Beam_ChainLightning",A))yield return null;
            Ok(castDone && !missile && harm[0]>0 && flight<.1f,$"style, beam (Chain Lightning): no missile; it strikes along the aim at once ({harm[0]} in {flight:F2} s)");
            Unpin();
            // Wedge (cone): the catalogue's one wedge is a weapon art.
            var shatter=AbilityLibrary.Get("earthshatter");
            CharacterSkills.Equip(0,"earthshatter",out _);
            float reach=Mathf.Min(shatter.range*.6f,2.2f);
            A=PinnedAt(new Vector3(0,0,reach));B=PinnedAt(new Vector3(reach,0,0));var Cb=PinnedAt(new Vector3(0,0,-reach));
            foreach(var _ in Frames(4))yield return null;
            foreach(var _ in CastAt(shatter,A.Center,"Style_3_Cone_Earthshatter",A,B,Cb))yield return null;
            Ok(castDone && harm[0]>0 && harm[1]==0 && harm[2]==0,$"style, cone (Earthshatter, a {shatter.radius:0}-degree wedge {shatter.range:0.#} m long): the creature {reach:0.#} m ahead is hurt ({harm[0]}), the ones as near to the side and behind are not ({harm[1]}, {harm[2]})");
            Unpin();
            // Ground zone.
            var storm=AbilityLibrary.Get("blizzard");
            CharacterSkills.Equip(0,"blizzard",out _);
            A=PinnedAt(new Vector3(0,0,7));B=PinnedAt(new Vector3(0,0,7+storm.radius+2.5f));
            foreach(var _ in Frames(4))yield return null;
            int lifeA=A.Life.CurrentHealth,lifeB=B.Life.CurrentHealth;
            foreach(var _ in CastAt(storm,A.transform.position+Vector3.up*.1f,"Style_4_GroundZone_Blizzard",A,B))yield return null;
            int first=lifeA-A.Life.CurrentHealth;
            foreach(var _ in Seconds(2.2f))yield return null;
            int later=lifeA-A.Life.CurrentHealth,outside=lifeB-B.Life.CurrentHealth;
            Shot("Style_4_GroundZone_Blizzard_later",true,false);
            Ok(castDone && later>first && later>0 && outside==0,$"style, ground zone (Blizzard, {storm.radius:0.#} m): it stands where it was aimed and goes on hurting the creature in it ({first} then {later} two seconds on); the one {storm.radius+2.5f:0.#} m beyond takes {outside}");
            Unpin();
            // The storm is left to blow out, so the next picture shows only the next spell.
            for(float end=Time.time+storm.duration+3;Time.time<end && Object.FindObjectsByType<SpellVisual>(FindObjectsSortMode.None).Length>0;)yield return null;
            foreach(var _ in Seconds(1))yield return null;
            // Self.
            var bone=AbilityLibrary.Get("bone_armor");
            CharacterSkills.Equip(0,"bone_armor",out _);
            float barrier=combat.Barrier;
            foreach(var _ in CastAt(bone,home+new Vector3(0,1,6),"Style_5_SelfBuff_BoneArmor"))yield return null;
            Ok(castDone && combat.Barrier>barrier,$"style, self (Bone Armor): nothing is thrown; the caster's own ward rises ({barrier:0} -> {combat.Barrier:0})");
            // Summon.
            var call=AbilityLibrary.Get("summon_wraith");
            CharacterSkills.Equip(0,"summon_wraith",out _);
            A=PinnedAt(new Vector3(0,0,6));foreach(var _ in Frames(4))yield return null;
            int life=A.Life.CurrentHealth;
            foreach(var _ in CastAt(call,A.Center,"Style_6_Summon_Wraith_called",A))yield return null;
            var wraith=Object.FindAnyObjectByType<WraithAlly>();
            bool came=wraith;
            for(float end=Time.time+6;Time.time<end && wraith && wraith.Strikes==0;)yield return null;
            Shot("Style_6_Summon_Wraith_strikes",true,false);
            int strikes=wraith?wraith.Strikes:0;int took=life-A.Life.CurrentHealth;
            foreach(var _ in CastAt(call,A.Center,null,A))yield return null;
            int allies=Object.FindObjectsByType<WraithAlly>(FindObjectsSortMode.None).Count(w=>w && w.gameObject.activeInHierarchy);
            Ok(castDone && came && strikes>0 && took>0 && allies<=2,$"style, summon (Summon Wraith through the staff): an ally appears ({came}), goes to the creature 6 m off and strikes it ({strikes} strike(s), {took} harm) with no further key press; called again there is still one ({Object.FindObjectsByType<WraithAlly>(FindObjectsSortMode.None).Length} object(s) this frame, the old one leaving)");
            foreach(var w in Object.FindObjectsByType<WraithAlly>(FindObjectsSortMode.None))Object.Destroy(w.gameObject);
            Unpin();
        }
        hp.Invulnerable=false;
    }
}
