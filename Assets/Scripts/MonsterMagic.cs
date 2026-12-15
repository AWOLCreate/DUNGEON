using System.Collections.Generic;
using UnityEngine;

// What abilities can do to a creature beyond damage: slow it, or drag it along the floor.
public sealed partial class MonsterBrain
{
    public static IReadOnlyList<MonsterBrain> Living=>group;
    float chillUntil, chillFactor=1;
    public float Chill=>Time.time<chillUntil?chillFactor:1;
    public bool Chilled=>Time.time<chillUntil;
    public void Slow(float factor,float seconds)
    {
        if(Life.IsDead || seconds<=0)return;
        chillFactor=Mathf.Clamp(factor,.2f,1);
        chillUntil=Mathf.Max(chillUntil,Time.time+seconds);
    }
    public void ClearSlow(){chillUntil=0;}
    // A horizontal pull resolved by the same collision-checked step as knockback: no passing through walls or floors.
    public void Drag(Vector3 toward,float strength)
    {
        if(Life.IsDead)return;
        var pull=toward-Pos;pull.y=0;
        if(pull.magnitude<.4f)return;
        var add=pull.normalized*strength*(1-data.resist);
        knock=Vector3.ClampMagnitude(knock+add,Mathf.Max(knock.magnitude,add.magnitude));
    }
    public Vector3 Center=>Pos+Vector3.up*data.height*.5f;
}
