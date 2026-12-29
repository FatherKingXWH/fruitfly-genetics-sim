using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class Bsl2Client385
{
    const string PROFILE = "Assets/Resources/URP_LabPostProfile.asset";
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/grade_20261229";
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_client385.txt";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static void Flush() { File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8); }

    struct Grade
    {
        public string name;
        public float exp, contrast, sat, sh, mid, hi, bloom, thr, temp, vig;
        public TonemappingMode tone;
    }

    static readonly Grade[] GRADES = {
        new Grade { name="G1_soft",   exp=0.42f, contrast=22f, sat=27f, sh=1.02f, mid=1.08f, hi=1.06f, bloom=0.10f, thr=1.35f, temp=2f, vig=0.03f, tone=TonemappingMode.Neutral },
        new Grade { name="G2_bright", exp=0.58f, contrast=20f, sat=28f, sh=1.05f, mid=1.10f, hi=1.08f, bloom=0.12f, thr=1.35f, temp=4f, vig=0.02f, tone=TonemappingMode.Neutral },
        new Grade { name="G3_airy",   exp=0.72f, contrast=18f, sat=28f, sh=1.06f, mid=1.12f, hi=1.10f, bloom=0.12f, thr=1.40f, temp=3f, vig=0.02f, tone=TonemappingMode.Neutral },
        new Grade { name="G4_warm",   exp=0.52f, contrast=24f, sat=30f, sh=1.00f, mid=1.12f, hi=1.08f, bloom=0.10f, thr=1.35f, temp=6f, vig=0.03f, tone=TonemappingMode.Neutral },
    };

    static void Apply(VolumeProfile p, Grade g)
    {
        if (p.TryGet(out ColorAdjustments ca)) { ca.postExposure.Override(g.exp); ca.contrast.Override(g.contrast); ca.saturation.Override(g.sat); }
        if (p.TryGet(out ShadowsMidtonesHighlights lg))
        {
            lg.shadows.Override(new Vector4(g.sh, g.sh, g.sh, 0f));
            lg.midtones.Override(new Vector4(g.mid, g.mid, g.mid, 0f));
            lg.highlights.Override(new Vector4(g.hi, g.hi, g.hi, 0f));
        }
        if (p.TryGet(out Bloom b)) { b.intensity.Override(g.bloom); b.threshold.Override(g.thr); }
        if (p.TryGet(out WhiteBalance wb)) wb.temperature.Override(g.temp);
        if (p.TryGet(out Vignette vg)) vg.intensity.Override(g.vig);
        if (p.TryGet(out Tonemapping tm)) tm.mode.Override(g.tone);
    }

    static void Shot(string name, Vector3 pos, Vector3 lookAt, float fov, int w, int h)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam385");
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.09f, 0.10f, 1f);
            cam.fieldOfView = fov; cam.nearClipPlane = 0.02f; cam.farClipPlane = 100f;
            cam.allowHDR = true; cam.allowMSAA = true;
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation((lookAt - pos).normalized, Vector3.up);
            var src = Camera.main;
            var sd = src != null ? src.GetComponent<UniversalAdditionalCameraData>() : null;
            var dd = go.AddComponent<UniversalAdditionalCameraData>();
            if (sd != null) { dd.renderShadows = sd.renderShadows; dd.antialiasing = sd.antialiasing; dd.antialiasingQuality = sd.antialiasingQuality; }
            dd.renderPostProcessing = true;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;
            cam.Render();
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(rt);
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
        L("  SHOT " + name);
    }

    [MenuItem("Tools/Art/BSL2/385 Grade Bright Compare")]
    static void Compare()
    {
        sb.Length = 0;
        L("== 385 bright grade compare " + DateTime.Now.ToString("s"));
        try
        {
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PROFILE);
            if (p == null) throw new Exception("profile missing");
            // 记录当前值
            float oExp = 0, oCon = 0, oSat = 0, oSh = 1, oMid = 1, oHi = 1, oB = 0, oT = 1, oTmp = 0, oV = 0;
            TonemappingMode oTone = TonemappingMode.Neutral;
            if (p.TryGet(out ColorAdjustments ca)) { oExp = ca.postExposure.value; oCon = ca.contrast.value; oSat = ca.saturation.value; }
            if (p.TryGet(out ShadowsMidtonesHighlights lg)) { oSh = lg.shadows.value.x; oMid = lg.midtones.value.x; oHi = lg.highlights.value.x; }
            if (p.TryGet(out Bloom bl)) { oB = bl.intensity.value; oT = bl.threshold.value; }
            if (p.TryGet(out WhiteBalance wb)) oTmp = wb.temperature.value;
            if (p.TryGet(out Vignette vg)) oV = vg.intensity.value;
            if (p.TryGet(out Tonemapping tm)) oTone = tm.mode.value;
            L("  CURRENT exp=" + oExp + " con=" + oCon + " sat=" + oSat + " sh=" + oSh + " mid=" + oMid + " hi=" + oHi + " bloom=" + oB + "/" + oT + " temp=" + oTmp + " vig=" + oV + " tone=" + oTone);

            Vector3 obsCam = new Vector3(-4.85f, 1.42f, -1.35f), obsLook = new Vector3(-5.95f, 0.96f, -0.55f);
            Vector3 mainCam = new Vector3(-4.6f, 1.65f, 2.9f), mainLook = new Vector3(1.5f, 2.1f, -3.95f);
            Shot("bright_before_obs", obsCam, obsLook, 42f, 1600, 1000);
            Shot("bright_before_main", mainCam, mainLook, 52f, 1600, 1000);
            foreach (var g in GRADES)
            {
                Apply(p, g);
                Shot("bright_" + g.name + "_obs", obsCam, obsLook, 42f, 1600, 1000);
                Shot("bright_" + g.name + "_main", mainCam, mainLook, 52f, 1600, 1000);
            }
            // 恢复
            Apply(p, new Grade { name = "restore", exp = oExp, contrast = oCon, sat = oSat, sh = oSh, mid = oMid, hi = oHi, bloom = oB, thr = oT, temp = oTmp, vig = oV, tone = oTone });
            L("RESTORED");
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[385] done -> " + LOG);
    }

    [MenuItem("Tools/Art/BSL2/386 Apply Bright Grade")]
    static void ApplyChosen()
    {
        sb.Length = 0;
        L("== 386 apply bright grade " + DateTime.Now.ToString("s"));
        try
        {
            string tf = "D:/UnityProjects/GeneticsExperiment_261216/Temp/bsl2_bright_grade.txt";
            string want = File.Exists(tf) ? File.ReadAllText(tf).Trim() : "G2_bright";
            Grade chosen = GRADES[1];
            foreach (var g in GRADES) if (g.name == want) chosen = g;
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PROFILE);
            Apply(p, chosen);
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();
            L("  APPLIED " + chosen.name + " exp=" + chosen.exp + " con=" + chosen.contrast + " sat=" + chosen.sat + " sh=" + chosen.sh + " mid=" + chosen.mid + " hi=" + chosen.hi + " bloom=" + chosen.bloom + " temp=" + chosen.temp + " vig=" + chosen.vig + " tone=" + chosen.tone);
            Shot("bright_applied_obs", new Vector3(-4.85f, 1.42f, -1.35f), new Vector3(-5.95f, 0.96f, -0.55f), 42f, 1600, 1000);
            Shot("bright_applied_main", new Vector3(-4.6f, 1.65f, 2.9f), new Vector3(1.5f, 2.1f, -3.95f), 52f, 1600, 1000);
        }
        catch (Exception e) { L("ERR " + e); }
        Flush();
        Debug.Log("[386] done -> " + LOG);
    }
}
