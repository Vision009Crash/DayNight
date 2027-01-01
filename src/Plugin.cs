using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

[BepInPlugin("vision009crash.daynight", "DayNight", "1.1.0")]
public partial class Plugin : BaseUnityPlugin
{
    bool newMap;
    bool onDayMap;
    Light[] suns;
    Color[] dayColors;
    float[] dayPowers;
    Color dayFog;
    Color dayAmbient;
    Color nightColor = new Color(0.35f, 0.5f, 1);
    Color nightGround = new Color(0.2f, 0.27f, 0.45f);
    Color sunsetColor = new Color(1, 0.55f, 0.25f);
    Color sunsetGround = new Color(1.4f, 0.7f, 0.42f);
    LightmapData[] dayLightmaps;
    Texture2D[] ground = new Texture2D[0];
    LightProbes gameProbes;
    LightProbes probes;
    SphericalHarmonicsL2[] dayProbes;
    SphericalHarmonicsL2[] nightProbes;
    Material daySky;
    Material sky;
    Material painter;
    Color painted;
    Color tint;
    float night;
    ConfigEntry<bool> on;
    ConfigEntry<KeyCode> key;
    ConfigEntry<bool> clock;
    ConfigEntry<float> dayLength;
    ConfigEntry<float> sunset;
    float hour = 12;
    int tab;
    static bool show;
    static Rect window = new Rect(300, 690, 260, 0);

    void Start()
    {
        painter = new Material(Shader.Find("Sprites/Default"));
        on = Config.Bind("General", "Enabled", true);
        key = Config.Bind("General", "Window key", KeyCode.F9);
        clock = Config.Bind("Clock", "On", true);
        dayLength = Config.Bind("Clock", "Day length in minutes", 20f);
        sunset = Config.Bind("Light", "Sunset strength", 0.4f);
        LoadSky();
        SceneManager.sceneLoaded += SceneLoaded;
        new Harmony(Info.Metadata.GUID).PatchAll();
        Logger.LogInfo("Ready");
    }

    void SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        bool day = dayMaps.ContainsKey(scene.name);
        bool dark = nightMaps.ContainsKey(scene.name);
        // small scenes loaded into the map don't change it
        if (!day && !dark && mode != LoadSceneMode.Single) return;

        skyMap = day || dark ? scene.name : null;
        skyShown = false;
        hidden.Clear();
        newMap = day;
        darkWater = false;
        if (day) return;
        onDayMap = false;
        Clean();
    }

    void Update()
    {
        if (Input.GetKeyDown(key.Value)) show = !show;
        if (clock.Value) MoveClock();
        ShowTime();
        // other mods can read the time here
        Shader.SetGlobalFloat("_DayHour", on.Value ? hour : 12);
        Shader.SetGlobalFloat("_DayNight", on.Value ? night : 0);
        if (skyShown && !SkyWanted()) RemoveSky();
        DarkWater();

        if (!on.Value)
        {
            if (onDayMap) BringBackDay();
            return;
        }
        if (newMap) LearnDay();
        if (!skyShown && SkyWanted()) PutSky();
        if (!onDayMap) return;
        // warm from 16:00, gone at 20:00, the same in the morning
        float fromNoon = Mathf.Abs(hour - 12);
        float glow = Mathf.InverseLerp(4, 6, fromNoon) * Mathf.InverseLerp(8, 6.5f, fromNoon);
        glow = Step(glow) * sunset.Value;
        // on these maps the game has already painted a sunset
        if (dayFog.r > dayFog.b * 2) glow = 0;
        tint = Color.Lerp(Color.Lerp(Color.white, sunsetGround, glow), nightGround, Step(night));
        for (int i = 0; i < suns.Length; i++)
        {
            if (suns[i] == null) continue;
            suns[i].color = Color.Lerp(Color.Lerp(dayColors[i], sunsetColor, glow), nightColor, night);
            suns[i].intensity = Mathf.Lerp(dayPowers[i], dayPowers[i] * 0.25f, night);
        }
        RenderSettings.fogColor = dayFog * tint;
        RenderSettings.ambientLight = dayAmbient * tint;
        if (painted != tint) Paint();
        if (skyShown) FollowClock();
    }

    // painting takes a few milliseconds, so the light changes in small steps
    float Step(float value)
    {
        return Mathf.Round(value * 200) / 200;
    }

    void MoveClock()
    {
        hour += Time.deltaTime * 24 / (dayLength.Value * 60);
        if (hour >= 24) hour -= 24;
        float fromNoon = Mathf.Abs(hour - 12);
        night = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(6, 9, fromNoon));
    }

    void LearnDay()
    {
        newMap = false;
        onDayMap = true;
        // only the lights of the map, other mods can have their own
        Scene map = SceneManager.GetActiveScene();
        suns = FindObjectsOfType<Light>().Where(light => light.type == LightType.Directional && light.gameObject.scene == map).ToArray();
        dayColors = suns.Select(light => light.color).ToArray();
        dayPowers = suns.Select(light => light.intensity).ToArray();
        dayFog = RenderSettings.fogColor;
        dayAmbient = RenderSettings.ambientLight;
        Clean();
        CopyGround();
        CopyProbes();
        CopySky();
        FindWater();
        painted = Color.clear;
    }

    void Clean()
    {
        foreach (Texture2D old in ground) Destroy(old);
        ground = new Texture2D[0];
        Destroy(probes);
        Destroy(sky);
    }

    void BringBackDay()
    {
        for (int i = 0; i < suns.Length; i++)
        {
            if (suns[i] == null) continue;
            suns[i].color = dayColors[i];
            suns[i].intensity = dayPowers[i];
        }
        RenderSettings.fogColor = dayFog;
        RenderSettings.ambientLight = dayAmbient;
        PaintWater(Color.white);
        LightmapSettings.lightmaps = dayLightmaps;
        if (probes != null) LightmapSettings.lightProbes = gameProbes;
        if (sky != null && RenderSettings.skybox == sky) RenderSettings.skybox = daySky;
        Clean();
        onDayMap = false;
        newMap = true;
    }

    void CopyGround()
    {
        dayLightmaps = LightmapSettings.lightmaps;
        LightmapData[] maps = LightmapSettings.lightmaps;
        ground = new Texture2D[maps.Length];
        for (int i = 0; i < maps.Length; i++)
        {
            ground[i] = new Texture2D(maps[i].lightmapColor.width, maps[i].lightmapColor.height, TextureFormat.RGBAHalf, false);
            ground[i].Apply(false, true);
            maps[i].lightmapColor = ground[i];
        }
        LightmapSettings.lightmaps = maps;
    }

    void CopyProbes()
    {
        gameProbes = LightmapSettings.lightProbes;
        if (gameProbes == null) return;
        probes = Instantiate(gameProbes);
        LightmapSettings.lightProbes = probes;
        dayProbes = probes.bakedProbes;
        nightProbes = probes.bakedProbes;
    }

    void CopySky()
    {
        daySky = RenderSettings.skybox;
        if (daySky == null || !daySky.HasProperty("_Tint")) return;
        sky = new Material(daySky);
        RenderSettings.skybox = sky;
    }

    void Paint()
    {
        PaintGround();
        PaintProbes();
        PaintWater(tint);
        if (sky != null) sky.SetColor("_Tint", daySky.GetColor("_Tint") * tint);
        painted = tint;
    }

    void PaintProbes()
    {
        if (probes == null) return;
        for (int i = 0; i < dayProbes.Length; i++)
        {
            for (int n = 0; n < 9; n++)
            {
                nightProbes[i][0, n] = dayProbes[i][0, n] * tint.r;
                nightProbes[i][1, n] = dayProbes[i][1, n] * tint.g;
                nightProbes[i][2, n] = dayProbes[i][2, n] * tint.b;
            }
        }
        probes.bakedProbes = nightProbes;
    }

    void PaintGround()
    {
        // the game packs its light, five times is the full value
        Color light = tint * 5;
        light.a = 1;
        painter.color = light;
        for (int i = 0; i < ground.Length; i++)
        {
            RenderTexture picture = RenderTexture.GetTemporary(ground[i].width, ground[i].height, 0, RenderTextureFormat.ARGBHalf);
            RenderTexture.active = picture;
            GL.Clear(false, true, Color.black);
            Graphics.Blit(dayLightmaps[i].lightmapColor, picture, painter);
            Graphics.CopyTexture(picture, ground[i]);
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(picture);
        }
    }

    void OnGUI()
    {
        if (!show) return;
        window = GUILayout.Window(9012, window, Draw, "DayNight");
        window.x = Mathf.Clamp(window.x, 0, Screen.width - window.width);
        window.y = Mathf.Clamp(window.y, 0, Screen.height - window.height);
    }

    internal static bool MouseOver()
    {
        Vector2 mouse = Input.mousePosition;
        mouse.y = Screen.height - mouse.y;
        return show && window.Contains(mouse);
    }

    void Draw(int id)
    {
        on.Value = GUILayout.Toggle(on.Value, "Enabled");
        int picked = GUILayout.Toolbar(tab, new[] { "Time", "Sky" });
        // the tabs have different heights
        if (picked != tab) window.height = 0;
        tab = picked;
        if (tab == 0) DrawTime();
        else DrawSky();
        GUI.DragWindow();
    }

    void DrawTime()
    {
        clock.Value = GUILayout.Toggle(clock.Value, "Clock");
        GUILayout.Label("Time: " + (int)hour + ":" + ((int)(hour * 60) % 60).ToString("00"));
        hour = GUILayout.HorizontalSlider(hour, 0, 23.99f);
        GUILayout.Label("Day length: " + dayLength.Value.ToString("0") + " min");
        dayLength.Value = GUILayout.HorizontalSlider(dayLength.Value, 1, 60);
        GUILayout.Label("Sunset: " + sunset.Value.ToString("0.00"));
        sunset.Value = GUILayout.HorizontalSlider(sunset.Value, 0, 1);
        GUILayout.Label("Night: " + night.ToString("0.00"));
        night = GUILayout.HorizontalSlider(night, 0, 1);
    }
}

// Moving a slider shouldn't turn the camera.
[HarmonyPatch(typeof(KAInput), nameof(KAInput.GetMouseButton), typeof(int))]
static class MouseHeld
{
    static void Postfix(ref bool __result) => __result = __result && !Plugin.MouseOver();
}
