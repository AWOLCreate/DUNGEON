using UnityEngine;

// Section 25: the exposed parameters of the volumetric light (VolumetricShafts). One live copy, like DarknessTuning.
[System.Serializable]
public sealed class VolumetricTuning
{
    public static VolumetricTuning Live=new();
    [Tooltip("Master switch. Also off whenever the player turns Atmosphere effects off.")]
    public bool enabled=true;
    [Tooltip("-1 follows the Lighting setting (Low/Medium/High); 0 off, 1 low (fire and magic glow only), 2 medium (plus shafts), 3 high (plus dust).")]
    [Range(-1,3)] public int quality=-1;
    [Tooltip("Resolution of each shaft: segments around and along the beam mesh.")]
    [Range(4,24)] public int segments=12;
    [Tooltip("Samples: stacked shells per shaft (softness of its core).")]
    [Range(1,4)] public int samples=3;
    [Tooltip("Scattering: how bright a shaft or glow is for the light that feeds it.")]
    [Range(0,2)] public float scattering=.55f;
    [Tooltip("Viewing distance: shafts and glows fade out past this many metres.")]
    public float viewDistance=38;
    [Tooltip("Local density by zone: open ruin, intermediate halls, deep chambers (multiplies scattering).")]
    public Vector3 zoneDensity=new(1,.85f,.75f);
    [Tooltip("Participating lights: how many point lights near the camera get a scattering glow.")]
    [Range(0,64)] public int participatingLights=24;
    [Tooltip("Shadow quality: 0 shafts ignore walls they cross (cheapest), 1 shafts are cut where a ray from the source meets stone.")]
    [Range(0,1)] public int shadowQuality=1;
    [Tooltip("Particle density: dust motes per shaft at high quality.")]
    [Range(0,200)] public int particleDensity=60;
    // The tier in force: the explicit quality, or the Lighting setting (0 Low, 1 Medium, 2 High) moved up one.
    public int Tier=>!enabled || !GameSettings.Atmosphere?0:quality>=0?quality:Mathf.Clamp(GameSettings.Lighting+1,1,3);
}
