using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Exposure tuning helper: reads Temp/exposure_tune.json and applies to URP_LabPostProfile + led_panel emission.
// Works in Edit mode or Play mode; for quick iteration without re-baking.
public static class ExposureTune
{
    [Serializable]
    class Settings
    {
        public float postExposure = -0.5f;
        public float contrast = 20f;
        public float saturation = 15f;
        public float temperature = -1f;
        public float tint = 0f;
        public float bloomIntensity = 0.35f;
        public float bloomThreshold = 0.9f;
        public float bloomScatter = 0.62f;
        public float vignetteIntensity = 0.15f;
        public float shadows = 1f;
        public float midtones = 1f;
        public float highlights = 1f;
        public float ledEmission = 2.6f;
    }

    static string LogPath
    {
        get { return Path.Combine(Application.dataPath, "../Temp/exposure_tune_log.txt"); }
    }

    static void Flush(StringBuilder sb)
    {
        try { File.WriteAllText(LogPath, sb.ToString(), new UTF8Encoding(false)); } catch { }
        Debug.Log("[ExposureTune]\n" + sb);
    }

    [MenuItem("Tools/URP/BSL2/59 Apply Exposure Tune Json")]
    public static void ApplyFromJson()
    {
        var sb = new StringBuilder();
        try
        {
            string jsonPath = Path.Combine(Application.dataPath, "../Temp/exposure_tune.json");
            if (!File.Exists(jsonPath)) { sb.AppendLine("no json: " + jsonPath); Flush(sb); return; }
            var st = JsonUtility.FromJson<Settings>(File.ReadAllText(jsonPath));
            sb.AppendLine("input: exp=" + st.postExposure + " contrast=" + st.contrast + " sat=" + st.saturation
                + " temp=" + st.temperature + " bloom=" + st.bloomIntensity + "/" + st.bloomThreshold + "/" + st.bloomScatter
                + " vig=" + st.vignetteIntensity + " shadows=" + st.shadows + " mid=" + st.midtones + " high=" + st.highlights
                + " led=" + st.ledEmission);

            const string path = "Assets/Resources/URP_LabPostProfile.asset";
            var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (prof == null) { sb.AppendLine("profile missing"); Flush(sb); return; }

            ColorAdjustments ca;
            if (prof.TryGet<ColorAdjustments>(out ca))
            {
                ca.postExposure.Override(st.postExposure);
                ca.contrast.Override(st.contrast);
                ca.saturation.Override(st.saturation);
                EditorUtility.SetDirty(ca);
            }
            WhiteBalance wb;
            if (prof.TryGet<WhiteBalance>(out wb))
            {
                wb.temperature.Override(st.temperature);
                EditorUtility.SetDirty(wb);
            }
            Bloom bl;
            if (prof.TryGet<Bloom>(out bl))
            {
                bl.intensity.Override(st.bloomIntensity);
                bl.threshold.Override(st.bloomThreshold);
                bl.scatter.Override(st.bloomScatter);
                EditorUtility.SetDirty(bl);
            }
            Vignette vg;
            if (prof.TryGet<Vignette>(out vg))
            {
                vg.intensity.Override(st.vignetteIntensity);
                EditorUtility.SetDirty(vg);
            }
            ShadowsMidtonesHighlights smh;
            if (prof.TryGet<ShadowsMidtonesHighlights>(out smh))
            {
                smh.shadows.Override(new Vector4(st.shadows, st.shadows, st.shadows, 0f));
                smh.midtones.Override(new Vector4(st.midtones, st.midtones, st.midtones, 0f));
                smh.highlights.Override(new Vector4(st.highlights, st.highlights, st.highlights, 0f));
                EditorUtility.SetDirty(smh);
            }
            EditorUtility.SetDirty(prof);

            int led = 0;
            foreach (var rgo in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (var r in rgo.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null || !m.name.StartsWith("led_panel")) continue;
                        m.SetColor("_EmissionColor", new Color(st.ledEmission, st.ledEmission * 2.7f / 2.6f, st.ledEmission * 2.85f / 2.6f, 1f));
                        m.EnableKeyword("_EMISSION");
                        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                        EditorUtility.SetDirty(m);
                        led++;
                    }
                }
            }
            AssetDatabase.SaveAssets();
            if (!EditorApplication.isPlaying)
            {
                var sc = SceneManager.GetActiveScene();
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sc);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc);
            }
            sb.AppendLine("applied: playing=" + EditorApplication.isPlaying + " ledMats=" + led);
            if (EditorApplication.isPlaying)
            {
                SceneView.RepaintAll();
                EditorApplication.QueuePlayerLoopUpdate();
            }
        }
        catch (Exception e) { sb.AppendLine("ERROR: " + e); }
        Flush(sb);
    }
}
