using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 370 系列：整体质感/调色方案对比（不改光图，不动几何与灯位）
public static class Bsl2Grade370
{
    const string WORK = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work";
    const string LOG = WORK + "/bsl2_grade370.txt";
    const string OUT = WORK + "/shots/grade_20261229";
    const string PROFILE = "Assets/Resources/URP_LabPostProfile.asset";
    static readonly StringBuilder sb = new StringBuilder();

    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { try { Directory.CreateDirectory(WORK); File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { } }
    static string F(float v) { return v.ToString("F3", CultureInfo.InvariantCulture); }

    struct Grade
    {
        public string name;
        public float exposure, contrast, saturation, shadows, midtones, highlights;
        public float bloomIntensity, bloomThreshold, temperature, vignette;
        public TonemappingMode tone;
    }

    static Grade[] Presets()
    {
        return new Grade[]
        {
            new Grade { name="A_clean",  exposure=0.10f, contrast=26f, saturation=22f, shadows=0.96f, midtones=1.02f, highlights=1.08f, bloomIntensity=0.14f, bloomThreshold=1.20f, temperature=1f,  vignette=0.06f, tone=TonemappingMode.ACES },
            new Grade { name="B_bright", exposure=0.22f, contrast=30f, saturation=26f, shadows=0.90f, midtones=1.00f, highlights=1.12f, bloomIntensity=0.10f, bloomThreshold=1.35f, temperature=2f,  vignette=0.06f, tone=TonemappingMode.Neutral },
            new Grade { name="C_moody",  exposure=0.05f, contrast=34f, saturation=20f, shadows=0.86f, midtones=0.98f, highlights=1.15f, bloomIntensity=0.12f, bloomThreshold=1.30f, temperature=0f,  vignette=0.18f, tone=TonemappingMode.ACES },
            new Grade { name="D_warm",   exposure=0.14f, contrast=28f, saturation=24f, shadows=0.94f, midtones=1.02f, highlights=1.10f, bloomIntensity=0.12f, bloomThreshold=1.25f, temperature=3f,  vignette=0.10f, tone=TonemappingMode.ACES },
            new Grade { name="E_neutral",exposure=0.18f, contrast=24f, saturation=24f, shadows=1.00f, midtones=1.00f, highlights=1.06f, bloomIntensity=0.08f, bloomThreshold=1.35f, temperature=0f,  vignette=0.04f, tone=TonemappingMode.Neutral },
            new Grade { name="F_aces",   exposure=0.20f, contrast=24f, saturation=26f, shadows=1.02f, midtones=1.02f, highlights=1.10f, bloomIntensity=0.08f, bloomThreshold=1.35f, temperature=1f,  vignette=0.04f, tone=TonemappingMode.ACES },
        };
    }

    static VolumeProfile LoadProfile()
    {
        var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PROFILE);
        if (p == null) throw new Exception("profile not found: " + PROFILE);
        return p;
    }

    static void Apply(VolumeProfile p, Grade g)
    {
        if (p.TryGet(out ColorAdjustments ca))
        {
            ca.postExposure.Override(g.exposure);
            ca.contrast.Override(g.contrast);
            ca.saturation.Override(g.saturation);
        }
        if (p.TryGet(out ShadowsMidtonesHighlights lg))
        {
            lg.shadows.Override(new Vector4(g.shadows, g.shadows, g.shadows, 0f));
            lg.midtones.Override(new Vector4(g.midtones, g.midtones, g.midtones, 0f));
            lg.highlights.Override(new Vector4(g.highlights, g.highlights, g.highlights, 0f));
        }
        if (p.TryGet(out Bloom b))
        {
            b.intensity.Override(g.bloomIntensity);
            b.threshold.Override(g.bloomThreshold);
        }
        if (p.TryGet(out WhiteBalance wb)) wb.temperature.Override(g.temperature);
        if (p.TryGet(out Vignette vg)) vg.intensity.Override(g.vignette);
        if (p.TryGet(out Tonemapping tm)) tm.mode.Override(g.tone);
    }

    static void Dump(VolumeProfile p, string tag)
    {
        L("---- " + tag);
        if (p.TryGet(out ColorAdjustments ca))
            L("  ColorAdjustments exp=" + F(ca.postExposure.value) + " contrast=" + F(ca.contrast.value) + " sat=" + F(ca.saturation.value));
        if (p.TryGet(out ShadowsMidtonesHighlights lg))
            L("  ShadowsMidtonesHighlights sh=" + F(lg.shadows.value.x) + " mid=" + F(lg.midtones.value.x) + " hi=" + F(lg.highlights.value.x));
        if (p.TryGet(out Bloom b))
            L("  Bloom int=" + F(b.intensity.value) + " thr=" + F(b.threshold.value) + " scatter=" + F(b.scatter.value));
        if (p.TryGet(out WhiteBalance wb)) L("  WhiteBalance temp=" + F(wb.temperature.value));
        if (p.TryGet(out Vignette vg)) L("  Vignette int=" + F(vg.intensity.value));
        if (p.TryGet(out Tonemapping tm)) L("  Tonemapping mode=" + tm.mode.value);
    }

    static void Shot(string name, Vector3 pos, Vector3 lookAt, float fov, int w, int h)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("__f370cam");
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov; cam.nearClipPlane = 0.03f; cam.farClipPlane = 80f;
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation((lookAt - pos).normalized, Vector3.up);
            var src = Camera.main;
            var sd = src != null ? src.GetComponent<UniversalAdditionalCameraData>() : null;
            var dd = go.AddComponent<UniversalAdditionalCameraData>();
            if (sd != null) { dd.renderShadows = sd.renderShadows; dd.antialiasing = sd.antialiasing; dd.antialiasingQuality = sd.antialiasingQuality; }
            dd.renderPostProcessing = true;
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(tex); rt.Release();
            L("  SHOT " + name + " " + w + "x" + h);
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }

    static void TakePair(string tag)
    {
        // 默认主视角（与 wall_main_done 一致）
        var sv = SceneView.lastActiveSceneView;
        if (sv != null && sv.camera != null)
        {
            Vector3 p = sv.camera.transform.position;
            Vector3 f = sv.camera.transform.forward;
            Shot(tag + "_main", p, p + f, sv.camera.fieldOfView, 1600, 1000);
            L("  main cam=" + p.ToString("F3") + " fwd=" + f.ToString("F3"));
        }
        // 客户反馈机位（固定可复现）
        Shot(tag + "_user", new Vector3(-4.6f, 1.65f, 2.9f), new Vector3(1.5f, 2.1f, -3.95f), 52f, 1600, 1000);
    }

    [MenuItem("Tools/Art/BSL2/370 Grade Compare")]
    static void Compare()
    {
        sb.Length = 0;
        L("== 370 grade compare " + DateTime.Now.ToString("s"));
        try
        {
            var p = LoadProfile();
            Dump(p, "ORIGINAL");

            // 记录原始参数
            float oExp = 0, oCon = 0, oSat = 0, oBI = 0, oBT = 0, oTemp = 0, oVig = 0;
            Vector4 oSh = Vector4.zero, oMid = Vector4.zero, oHi = Vector4.zero;
            TonemappingMode oTone = TonemappingMode.ACES;
            if (p.TryGet(out ColorAdjustments ca0)) { oExp = ca0.postExposure.value; oCon = ca0.contrast.value; oSat = ca0.saturation.value; }
            if (p.TryGet(out ShadowsMidtonesHighlights lg0)) { oSh = lg0.shadows.value; oMid = lg0.midtones.value; oHi = lg0.highlights.value; }
            if (p.TryGet(out Bloom b0)) { oBI = b0.intensity.value; oBT = b0.threshold.value; }
            if (p.TryGet(out WhiteBalance wb0)) oTemp = wb0.temperature.value;
            if (p.TryGet(out Vignette vg0)) oVig = vg0.intensity.value;
            if (p.TryGet(out Tonemapping tm0)) oTone = tm0.mode.value;

            TakePair("grade_before");

            foreach (var g in Presets())
            {
                Apply(p, g);
                Dump(p, "PRESET " + g.name);
                TakePair("grade_" + g.name);
            }

            // 恢复原始，避免污染磁盘
            Apply(p, new Grade { name="restore", exposure=oExp, contrast=oCon, saturation=oSat,
                shadows=oSh.x, midtones=oMid.x, highlights=oHi.x,
                bloomIntensity=oBI, bloomThreshold=oBT, temperature=oTemp, vignette=oVig, tone=oTone });
            Dump(p, "RESTORED");
            L("DONE (profile unchanged on disk)");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[370] done -> " + LOG);
    }

    // 373 材质表面质感审计：按材质汇总金属度/光滑度与使用情况
    [MenuItem("Tools/Art/BSL2/373 Audit Material Finish")]
    static void AuditFinish()
    {
        sb.Length = 0;
        L("== 373 material finish audit " + DateTime.Now.ToString("s"));
        try
        {
            var map = new System.Collections.Generic.Dictionary<string, int>();
            var matMap = new System.Collections.Generic.Dictionary<string, Material>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    if (!map.ContainsKey(m.name)) { map[m.name] = 0; matMap[m.name] = m; }
                    map[m.name]++;
                }
            }
            var list = new System.Collections.Generic.List<string>(map.Keys);
            list.Sort((a, b) => map[b].CompareTo(map[a]));
            L("unique=" + list.Count);
            foreach (var n in list)
            {
                var m = matMap[n];
                string met = m.HasProperty("_Metallic") ? F(m.GetFloat("_Metallic")) : "-";
                string smo = m.HasProperty("_Smoothness") ? F(m.GetFloat("_Smoothness")) : "-";
                string col = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString("F2") : "-";
                L("  count=" + map[n].ToString().PadLeft(4) + "  " + n
                    + "  shader=" + m.shader.name + "  met=" + met + " smooth=" + smo + " col=" + col);
            }
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[373] done -> " + LOG);
    }

    // 应用指定方案并持久化（参数来自 Temp/bsl2_grade_apply.txt，格式同预设字段）
    [MenuItem("Tools/Art/BSL2/371 Apply Chosen Grade")]
    static void ApplyChosen()
    {
        sb.Length = 0;
        L("== 371 apply chosen grade " + DateTime.Now.ToString("s"));
        try
        {
            string f = @"D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_grade_apply.txt";
            var g = Presets()[0];
            if (File.Exists(f))
            {
                var kv = File.ReadAllText(f).Trim().Split(';');
                foreach (var item in kv)
                {
                    var sp = item.Split('=');
                    if (sp.Length != 2) continue;
                    float v;
                    if (!float.TryParse(sp[1], NumberStyles.Float, CultureInfo.InvariantCulture, out v)) continue;
                    switch (sp[0].Trim())
                    {
                        case "exposure": g.exposure = v; break;
                        case "contrast": g.contrast = v; break;
                        case "saturation": g.saturation = v; break;
                        case "shadows": g.shadows = v; break;
                        case "midtones": g.midtones = v; break;
                        case "highlights": g.highlights = v; break;
                        case "bloomIntensity": g.bloomIntensity = v; break;
                        case "bloomThreshold": g.bloomThreshold = v; break;
                        case "temperature": g.temperature = v; break;
                        case "vignette": g.vignette = v; break;
                        case "tone": g.tone = v > 1.5f ? TonemappingMode.ACES : (v > 0.5f ? TonemappingMode.Neutral : TonemappingMode.None); break;
                    }
                }
            }
            var p = LoadProfile();
            Apply(p, g);
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();
            Dump(p, "APPLIED " + g.name);
            TakePair("grade_final");
            L("SAVED PROFILE + FINAL SHOTS");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[371] done -> " + LOG);
    }
}
