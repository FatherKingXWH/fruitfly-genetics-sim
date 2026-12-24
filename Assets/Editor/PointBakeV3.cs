using System;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PointBakeV3
{
    const int NO_DIRECT_LAYER = 30;
    const string LIGHTING_SETTINGS_PATH = "Assets/Settings/BSL2_LightingSettings.lighting";

    static void Log(string s) { Debug.Log("[PointBakeV3] " + s); }
    static void Flush() { }

    static void SetProp(object obj, string name, object val)
    {
        if (obj == null) return;
        var t = obj.GetType();
        var p = t.GetProperty(name, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        if (p != null && p.CanWrite)
        {
            object cv = val;
            if (p.PropertyType.IsEnum) cv = Enum.Parse(p.PropertyType, val.ToString(), true);
            else if (p.PropertyType == typeof(float)) cv = Convert.ToSingle(val, System.Globalization.CultureInfo.InvariantCulture);
            else if (p.PropertyType == typeof(int)) cv = Convert.ToInt32(val, System.Globalization.CultureInfo.InvariantCulture);
            p.SetValue(obj, cv, null);
            return;
        }
        var f = t.GetField(name, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        if (f != null)
        {
            object cv = val;
            if (f.FieldType.IsEnum) cv = Enum.Parse(f.FieldType, val.ToString(), true);
            else if (f.FieldType == typeof(float)) cv = Convert.ToSingle(val, System.Globalization.CultureInfo.InvariantCulture);
            else if (f.FieldType == typeof(int)) cv = Convert.ToInt32(val, System.Globalization.CultureInfo.InvariantCulture);
            f.SetValue(obj, cv);
        }
    }

    [MenuItem("Tools/Rollback/Prepare Point-Light Bake v3")]
    public static void Prepare()
    {
        var sb = new StringBuilder();
        try
        {
            var scene = SceneManager.GetActiveScene();
            int layerSet = 0;
            string[] shells = { "Shell_Walls", "Shell_Ceiling", "Shell_Coves" };
            foreach (var nm in shells)
            {
                var go = GameObject.Find("Lab_BSL2_Model/Visual/Shell/" + nm);
                if (go == null) { sb.AppendLine("WARN no " + nm); continue; }
                foreach (var tr in go.GetComponentsInChildren<Transform>(true))
                {
                    tr.gameObject.layer = NO_DIRECT_LAYER;
                    layerSet++;
                }
            }
            sb.AppendLine("layer30 renderers=" + layerSet);

            try { Lightmapping.Clear(); sb.AppendLine("Lightmapping.Clear ok"); }
            catch (Exception ex) { sb.AppendLine("Clear fail: " + ex.Message); }

            int emisCleared = 0, ledSeen = 0;
            foreach (var rootGo in scene.GetRootGameObjects())
            {
                foreach (var r in rootGo.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null || !m.name.EndsWith("_Baked")) continue;
                        if (m.name.StartsWith("led_panel"))
                        {
                            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                            m.EnableKeyword("_EMISSION");
                            EditorUtility.SetDirty(m);
                            ledSeen++;
                            continue;
                        }
                        if (m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f) continue;
                        if (m.HasProperty("_EmissionColor"))
                        {
                            m.SetColor("_EmissionColor", Color.black);
                            m.DisableKeyword("_EMISSION");
                            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                            EditorUtility.SetDirty(m);
                            emisCleared++;
                        }
                    }
                }
            }
            sb.AppendLine("materials emisCleared=" + emisCleared + " led=" + ledSeen);

            int pts = 0, otherOff = 0;
            foreach (var rootGo in scene.GetRootGameObjects())
            {
                foreach (var l in rootGo.GetComponentsInChildren<Light>(true))
                {
                    if (l == null) continue;
                    if (l.name.StartsWith("BSL2_PanelLight_"))
                    {
                        Vector3 p = l.transform.position;
                        l.type = LightType.Point;
                        l.transform.rotation = Quaternion.identity;
                        l.transform.position = new Vector3(p.x, p.y - 0.05f, p.z);
                        l.intensity = 1.9f;
                        l.range = 10f;
                        l.color = new Color(0.97f, 0.98f, 1.0f);
                        l.shadows = LightShadows.Soft;
                        l.shadowAngle = 22f;
                        l.lightmapBakeType = LightmapBakeType.Baked;
                        l.enabled = true;
                        l.cullingMask = ~(1 << NO_DIRECT_LAYER);
                        l.bounceIntensity = 1f;
                        pts++;
                    }
                    else
                    {
                        l.enabled = false;
                        otherOff++;
                    }
                }
            }
            sb.AppendLine("pointLights=" + pts + " otherOff=" + otherOff);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.30f, 0.31f, 0.33f, 1f);
            RenderSettings.ambientIntensity = 1f;
            DynamicGI.UpdateEnvironment();

            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LIGHTING_SETTINGS_PATH);
            if (ls == null) { sb.AppendLine("no lighting settings asset"); Debug.Log("[PointBakeV3] " + sb); return; }
            SetProp(ls, "lightmapper", "ProgressiveGPU");
            SetProp(ls, "lightmapResolution", 200f);
            SetProp(ls, "lightmapMaxSize", 4096);
            SetProp(ls, "lightmapPadding", 4);
            SetProp(ls, "bakedGI", true);
            SetProp(ls, "realtimeGI", false);
            SetProp(ls, "directSampleCount", 20);
            SetProp(ls, "indirectSampleCount", 128);
            SetProp(ls, "environmentSampleCount", 32);
            SetProp(ls, "maxBounces", 2);
            SetProp(ls, "minBounces", 1);
            SetProp(ls, "ao", false);
            SetProp(ls, "filteringMode", "Auto");
            SetProp(ls, "denoiserTypeDirect", "OpenImage");
            SetProp(ls, "denoiserTypeIndirect", "OpenImage");
            SetProp(ls, "lightmapCompression", "None");
            EditorUtility.SetDirty(ls);
            AssetDatabase.SaveAssets();
            Lightmapping.lightingSettings = ls;
            sb.AppendLine("ls set: res=200 direct=20 indirect=128 env=32 bounces=2 OIDN");

            var gp = GameObject.Find("Lab_BSL2_Model/Visual/Shell/Shell_LightPanels");
            if (gp != null)
            {
                var r = gp.GetComponent<MeshRenderer>();
                sb.AppendLine("LightPanels layer=" + gp.layer + " flags=" + GameObjectUtility.GetStaticEditorFlags(gp) + " mats=" + r.sharedMaterials.Length);
                GameObjectUtility.SetStaticEditorFlags(gp, StaticEditorFlags.ContributeGI);
                r.receiveGI = ReceiveGI.Lightmaps;
                r.scaleInLightmap = 1f;
                EditorUtility.SetDirty(gp);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            sb.AppendLine("saved");
        }
        catch (Exception e) { sb.AppendLine("ERR " + e); }
        Debug.Log("[PointBakeV3] " + sb);
    }

    [MenuItem("Tools/Rollback/Polish LED Panels Emission")]
    public static void PolishLedPanels()
    {
        int n = 0;
        foreach (var rgo in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (var r in rgo.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    if (m != null && m.name.StartsWith("led_panel"))
                    {
                        m.SetColor("_EmissionColor", new Color(2.6f, 2.7f, 2.85f, 1f));
                        m.EnableKeyword("_EMISSION");
                        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                        EditorUtility.SetDirty(m);
                        n++;
                    }
                }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("[PointBakeV3] led emission polished mats=" + n);
    }

    [MenuItem("Tools/Rollback/Start Bake v3 Async")]
    public static void StartBake()
    {
        var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LIGHTING_SETTINGS_PATH);
        if (ls == null) { Debug.Log("[PointBakeV3] no ls"); return; }
        Lightmapping.lightingSettings = ls;
        if (Lightmapping.isRunning) { Debug.Log("[PointBakeV3] already running"); return; }
        Lightmapping.BakeAsync();
        Debug.Log("[PointBakeV3] BakeAsync started");
    }
}
