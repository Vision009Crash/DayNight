using BepInEx.Configuration;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

// The new sky: sun, moon, stars, aurora and thin clouds.
public partial class Plugin
{
    Dictionary<string, float> nightMaps = new Dictionary<string, float>
    {
        { "OpenOceanNightDO", 0.4f },
        { "OpenOceanNorthernLightsDO", 1.4f },
        { "HubArctic01DO", 1f },
        { "ScuttleclawIslandDO", 0.3f },
        { "HubVanaheimNightDO", 0.6f },
        { "ZipplebackIslandDO", 0.2f },
        { "GlacierIslandDO", 0.7f },
        { "HobblegruntIslandDO", 0.3f }
    };
    Dictionary<string, int> dayMaps = new Dictionary<string, int>
    {
        { "HubSchoolDO", 0 },
        { "HubTrainingDO", 0 },
        { "HubBerkDO", 0 },
        { "HubBerkNewDO", 0 },
        { "HubWilderness01DO", 0 },
        { "FarmingDO", 0 },
        { "OpenOceanDO", 1 },
        { "OpenOceanRemoteDO", 1 },
        { "OpenOceanVanaheimDO", 1 },
        { "HubVanaheimDO", 1 },
        { "HubWarlordIslandDO", 1 },
        { "HubLookoutDO", 2 },
        { "ArmorWingIslandDO", 2 },
        { "HubEruptodonIslandDO", 2 },
        { "OpenOceanWarlordDO", 2 },
        { "HubDragonsEdgeDO", 3 },
        { "HubAuctionIslandDO", 3 },
        { "BerkDocksDO", 3 },
        { "MudrakerIslandDO", 3 },
        { "HubDeathsongIslandDO", 3 },
        { "TitanIslandDO", 3 },
        { "DarkDeepDO", 3 },
        { "HubCenoteDO", 3 },
        { "HubDragonIslandDO", 4 },
        { "HelheimsGateDO", 4 }
    };
    // day, golden day, sunset, evening, grey sky
    Color[] dayTops = { new Color(0.18f, 0.4f, 0.75f), new Color(0.25f, 0.42f, 0.68f), new Color(0.24f, 0.14f, 0.27f), new Color(0.36f, 0.36f, 0.52f), new Color(0.34f, 0.37f, 0.43f) };
    Color[] dayHorizons = { new Color(0.7f, 0.85f, 0.94f), new Color(0.95f, 0.8f, 0.6f), new Color(0.88f, 0.42f, 0.18f), new Color(0.94f, 0.68f, 0.52f), new Color(0.62f, 0.6f, 0.62f) };
    Color[] sunColors = { new Color(1, 0.93f, 0.75f), new Color(1, 0.88f, 0.62f), new Color(1, 0.62f, 0.28f), new Color(1, 0.8f, 0.55f), new Color(0.85f, 0.83f, 0.8f) };
    float[] sunHeights = { 0.6f, 0.4f, 0.15f, 0.25f, 0.6f };
    string[] oldSky = { "PfCresentMoon", "PfNorthernLights" };
    List<GameObject> hidden = new List<GameObject>();
    float[] steps = { 12, 24, 40 };
    string[] colorNames = { "Classic", "Green", "Teal", "Pink" };
    Color[] bottoms = { new Color(0.1f, 1, 0.45f), new Color(0.2f, 1, 0.2f), new Color(0.1f, 0.85f, 0.9f), new Color(1, 0.25f, 0.6f) };
    Color[] tops = { new Color(0.5f, 0.2f, 0.9f), new Color(0.6f, 1, 0.2f), new Color(0.7f, 0.25f, 0.7f), new Color(0.4f, 0.2f, 1) };
    Material newSky;
    Material oldSkybox;
    string skyMap;
    bool skyShown;
    int look;
    Vector3 noon;
    ConfigEntry<bool> skyOn;
    ConfigEntry<int> quality;
    ConfigEntry<int> skyColors;
    ConfigEntry<float> colorShift;
    ConfigEntry<float> clouds;
    ConfigEntry<float> aurora;

    void LoadSky()
    {
        using (Stream file = Assembly.GetExecutingAssembly().GetManifestResourceStream("nightsky"))
        {
            byte[] data = new byte[file.Length];
            file.Read(data, 0, data.Length);
            AssetBundle bundle = AssetBundle.LoadFromMemory(data);
            newSky = bundle.LoadAllAssets<Material>()[0];
            bundle.Unload(false);
        }
        skyOn = Config.Bind("Sky", "New sky", true);
        quality = Config.Bind("Sky", "Quality", 1);
        skyColors = Config.Bind("Sky", "Colors", 0);
        colorShift = Config.Bind("Sky", "Color shift", 0f);
        clouds = Config.Bind("Sky", "Clouds", 0.5f);
        foreach (string name in new[] { "AuroraSpeed", "MilkyWay", "Twinkle", "Shooting", "MoonSize", "MoonShadow", "SunSize", "Clouds" })
        {
            newSky.SetFloat("_" + name, Config.Bind("Sky", name, newSky.GetFloat("_" + name)).Value);
        }
        newSky.SetFloat("_Steps", steps[quality.Value]);
        SetColors();
    }

    bool SkyWanted()
    {
        return skyMap != null && on.Value && skyOn.Value;
    }

    void PutSky()
    {
        skyShown = true;
        oldSkybox = RenderSettings.skybox;
        bool night = nightMaps.ContainsKey(skyMap);
        aurora = Config.Bind("Aurora", skyMap, night ? nightMaps[skyMap] : 0.3f);
        newSky.SetFloat("_Aurora", aurora.Value);

        Vector3 light = new Vector3(0.4f, 0.5f, 1);
        if (RenderSettings.sun != null) light = -RenderSettings.sun.transform.forward;
        if (night) NightMap(light);
        else
        {
            look = dayMaps[skyMap];
            noon = light;
            noon.y = sunHeights[look];
        }
        RenderSettings.skybox = newSky;
    }

    void RemoveSky()
    {
        skyShown = false;
        RenderSettings.skybox = oldSkybox;
        foreach (GameObject old in hidden)
        {
            if (old != null) old.SetActive(true);
        }
        hidden.Clear();
        Shader.SetGlobalColor("_SkyShadow", Color.clear);
    }

    void NightMap(Vector3 light)
    {
        newSky.SetFloat("_Night", 1);
        newSky.SetFloat("_Dark", 1);
        newSky.SetFloat("_Clouds", clouds.Value);
        newSky.SetColor("_Horizon", RenderSettings.fogColor);
        CloudShadow(RenderSettings.fogColor * 0.8f);
        light.y = 0.35f;
        newSky.SetVector("_Moon", light);
        foreach (string part in oldSky)
        {
            GameObject old = GameObject.Find(part);
            if (old == null) continue;
            old.SetActive(false);
            hidden.Add(old);
        }
    }

    void FollowClock()
    {
        float sunset = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(4, 6.5f, Mathf.Abs(hour - 12)));
        float dusk = Mathf.Clamp01(night * 2);
        Color fog = RenderSettings.fogColor;

        // day, then sunset, then a dark sky without stars
        Color top = Color.Lerp(dayTops[look], dayTops[2], sunset);
        Color horizon = Color.Lerp(dayHorizons[look], dayHorizons[2], sunset);
        Color sun = Color.Lerp(sunColors[look], sunColors[2], sunset);
        newSky.SetColor("_DayTop", Color.Lerp(top, newSky.GetColor("_Top"), dusk));
        newSky.SetColor("_DayHorizon", Color.Lerp(horizon, fog, dusk));
        newSky.SetColor("_SunColor", Color.Lerp(sun, fog, dusk));
        newSky.SetColor("_Horizon", fog);
        newSky.SetFloat("_Clouds", clouds.Value);
        newSky.SetFloat("_Dark", dusk);
        CloudShadow(Color.Lerp(Color.Lerp(top, horizon, 0.5f) * 0.75f, fog * 0.8f, dusk));

        // stars, moon and aurora
        newSky.SetFloat("_Night", Mathf.Clamp01(night * 2 - 1));

        // the sun is up from 5:30 to 18:30, the moon from 19:00 to 5:00
        float fromMidnight = hour < 12 ? hour : hour - 24;
        newSky.SetVector("_Sun", Circle((hour - 12) / 6.5f, noon.y));
        newSky.SetVector("_Moon", Circle(fromMidnight / 5, 0.35f));
    }

    // -1 is rising, 0 is the highest point, 1 is setting
    Vector3 Circle(float time, float height)
    {
        float angle = time * Mathf.PI / 2;
        Vector3 side = Vector3.Cross(Vector3.up, noon);
        Vector3 place = noon * Mathf.Cos(angle) + side * Mathf.Sin(angle);
        place.y = height * Mathf.Cos(angle);
        return place;
    }

    // cloud mods can take this color for the bottoms of their clouds
    void CloudShadow(Color color)
    {
        color.a = 1;
        Shader.SetGlobalColor("_SkyShadow", color);
    }

    void DrawSky()
    {
        skyOn.Value = GUILayout.Toggle(skyOn.Value, "New sky");
        quality.Value = GUILayout.Toolbar(quality.Value, new[] { "Low", "Medium", "High" });
        newSky.SetFloat("_Steps", steps[quality.Value]);
        skyColors.Value = GUILayout.Toolbar(skyColors.Value, colorNames);
        GUI.color = Shifted(bottoms[skyColors.Value]);
        GUILayout.Label("Aurora color: " + colorShift.Value.ToString("0.00"));
        colorShift.Value = GUILayout.HorizontalSlider(colorShift.Value, 0, 1);
        GUI.color = Color.white;
        SetColors();
        if (skyShown)
        {
            GUILayout.Label("Aurora on this map: " + aurora.Value.ToString("0.00"));
            aurora.Value = GUILayout.HorizontalSlider(aurora.Value, 0, 2);
            newSky.SetFloat("_Aurora", aurora.Value);
        }
        SkySlider("Aurora speed", "AuroraSpeed", 0, 3);
        SkySlider("Milky Way", "MilkyWay", 0, 1);
        SkySlider("Twinkle", "Twinkle", 0, 1);
        SkySlider("Shooting stars per minute", "Shooting", 0, 30);
        SkySlider("Moon size", "MoonSize", 0.01f, 0.1f);
        SkySlider("Moon shadow", "MoonShadow", 0, 1);
        SkySlider("Sun size", "SunSize", 0.01f, 0.1f);
        SkySlider("Clouds", "Clouds", 0, 1);
    }

    void SkySlider(string label, string name, float min, float max)
    {
        var setting = Config.Bind("Sky", name, 0.5f);
        GUILayout.Label(label + ": " + setting.Value.ToString("0.00"));
        setting.Value = GUILayout.HorizontalSlider(setting.Value, min, max);
        newSky.SetFloat("_" + name, setting.Value);
    }

    // moves the color around the rainbow, 0 and 1 leave it as it was
    Color Shifted(Color color)
    {
        Color.RGBToHSV(color, out float hue, out float strength, out float light);
        return Color.HSVToRGB(Mathf.Repeat(hue + colorShift.Value, 1), strength, light);
    }

    void SetColors()
    {
        newSky.SetColor("_AuroraColor", Shifted(bottoms[skyColors.Value]));
        newSky.SetColor("_AuroraTop", Shifted(tops[skyColors.Value]));
    }
}
