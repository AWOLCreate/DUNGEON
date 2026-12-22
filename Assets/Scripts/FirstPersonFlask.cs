using System.Collections.Generic;
using UnityEngine;

// The draught in the hand that drinks it: a small stout bottle, turned on the lathe here since the game has no model of one. Shown only
// in the player's own view, only while they drink.
public sealed partial class FirstPersonViewModel
{
    Transform flask;int flaskSide;
    void Flask()
    {
        bool show=reaching=="Drink" && Time.time-reached<reachFor+.12f && reach>.15f && (flaskSide==0?OffAway || !off.shown && !twin.shown:!main.shown);
        if(!show){if(flask)flask.gameObject.SetActive(false);return;}
        if(!flask)flask=Blown(transform);
        flask.gameObject.SetActive(true);
        var turn=flaskSide==0?Shown.offTurn:Shown.turn;
        // Held round its foot, the belly and the neck standing out of the fist.
        flask.localRotation=turn;flask.localScale=Vector3.one*1.2f;flask.localPosition=(flaskSide==0?Shown.off:Shown.grip)+turn*new Vector3(0,.042f,.006f);
    }
    static Transform Blown(Transform parent)
    {
        var root=new GameObject("Flask (own view)").transform;root.SetParent(parent,false);
        // Across and up, in centimetres: a thick foot, a round belly, a short neck with a rolled lip.
        Part("Glass",new[]{(0,-4.6f),(1.75f,-4.6f),(2.0f,-4.3f),(2.15f,-3.2f),(2.2f,-1.2f),(2.05f,.6f),(1.55f,1.9f),(.98f,2.7f),(.86f,3.5f),(.86f,4.3f),(1.16f,4.5f),(1.2f,4.9f),(1.02f,5.1f),(.72f,5.05f),(.70f,4.2f)},new Color(.30f,.085f,.045f),.94f);
        Part("Cord",new[]{(1.0f,2.62f),(1.16f,2.8f),(1.0f,2.98f),(1.12f,3.15f),(.98f,3.34f)},new Color(.42f,.31f,.18f),.12f);
        return root;
        void Part(string name,(float r,float y)[] line,Color tint,float smooth)
        {
            const int Round=22;var v=new List<Vector3>();var t=new List<int>();
            for(int i=0;i<line.Length;i++)for(int k=0;k<=Round;k++){float a=k*Mathf.PI*2/Round;v.Add(new Vector3(Mathf.Cos(a)*line[i].r,line[i].y,Mathf.Sin(a)*line[i].r)*.01f);}
            for(int i=0;i<line.Length-1;i++)for(int k=0;k<Round;k++){int a=i*(Round+1)+k,b=a+Round+1;t.AddRange(new[]{a,b,a+1,a+1,b,b+1});}
            var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();
            var go=new GameObject(name);go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.AddComponent<MeshRenderer>();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.SetColor("_BaseColor",tint);m.SetFloat("_Smoothness",smooth);r.sharedMaterial=m;
        }
    }
    void HideFlask(bool hide){if(flask)foreach(var r in flask.GetComponentsInChildren<Renderer>())r.forceRenderingOff=hide;}
}
