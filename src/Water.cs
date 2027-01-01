using System.Linq;
using UnityEngine;

// SSRWater and the foam under waterfalls ignore the light of the map, so they get their night color here
public partial class Plugin
{
    Renderer[] waters;
    ParticleSystem[] foams;
    Color[] dayFoams;
    bool darkWater;
    void FindWater()
    {
        waters = FindObjectsOfType<Renderer>().Where(IsWater).ToArray();
        foams = FindObjectsOfType<ParticleSystem>().Where(foam => foam.name.StartsWith("PfPrtWater") || foam.name.StartsWith("PfPrtHWPortalWater")).ToArray();
        dayFoams = foams.Select(foam => foam.main.startColor.color).ToArray();
    }


    // maps where it is always night
    void DarkWater()
    {
        if (skyMap == null || !nightMaps.ContainsKey(skyMap) || darkWater == on.Value) return;
        darkWater = on.Value;
        if (darkWater) FindWater();
        PaintWater(darkWater ? nightGround : Color.white);
    }

    bool IsWater(Renderer thing)
    {
        return thing.sharedMaterial != null && thing.sharedMaterial.shader.name == "spirtix/SSRWater";
    }

    void PaintWater(Color light)
    {
        MaterialPropertyBlock paint = new MaterialPropertyBlock();
        foreach (Renderer water in waters)
        {
            if (water == null) continue;
            paint.SetColor("_Color", water.sharedMaterial.GetColor("_Color") * light);
            water.SetPropertyBlock(paint);
        }
        for (int i = 0; i < foams.Length; i++)
        {
            if (foams[i] == null) continue;
            ParticleSystem.MainModule foam = foams[i].main;
            foam.startColor = dayFoams[i] * light;
        }
    }
}