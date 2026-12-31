using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class Bsl2Diag412
{
    const string OUT = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag412.txt";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static void Shot(string name, Vector3 cam, Vector3 look, float fov = 38f)
    {
        Directory.CreateDirectory(OUT);
        var go = new GameObject("_ShotCam412");
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.08f, 0.09f, 0.10f, 1f);
        c.fieldOfView = fov; c.nearClipPlane = 0.02f; c.farClipPlane = 60f;
        go.transform.position = cam; go.transform.LookAt(look);
        var rt = new RenderTexture(1000, 800, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4;
        c.targetTexture = rt; c.Render();
        var tex = new Texture2D(1000, 800, TextureFormat.RGB24, false);
        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1000, 800), 0, 0); tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(OUT, name + ".png"), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
        L("SHOT " + name);
    }

    // 为显微镜 12 个槽建立独占可发光副本
    static Material[] MakeLitSet(MeshRenderer r, float boost)
    {
        var src = r.sharedMaterials;
        var res = new Material[src.Length];
        for (int i = 0; i < src.Length; i++)
        {
            var m = UnityEngine.Object.Instantiate(src[i]);
            m.name = "MicAB_" + boost.ToString("F2") + "_" + i;
            if (m.HasProperty("_EmissionColor"))
            {
                var bc = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
                // 对深色部件（镜片/转塔/印字）保持克制，对机身与底座提亮明显
                float lum = 0.2126f * bc.r + 0.7152f * bc.g + 0.0722f * bc.b;
                float k = lum < 0.20f ? boost * 0.35f : boost;
                if (m.shader.name.Contains("Triplanar"))
                    m.SetColor("_EmissionColor", new Color(k, k, k, 1f));
                else
                    m.SetColor("_EmissionColor", new Color(bc.r * k, bc.g * k, bc.b * k, 1f));
            }
            if (m.HasProperty("_GIWeight")) m.SetFloat("_GIWeight", 1f);
            res[i] = m;
        }
        return res;
    }

    [MenuItem("Tools/Art/BSL2/412 Microscope Emission A/B")]
    static void Run()
    {
        sb.Length = 0;
        L("== 412 " + DateTime.Now.ToString("s"));
        try
        {
            var go = GameObject.Find("Group_观察台/双目显微镜/E36_Microscope");
            if (go == null) { L("MISSING microscope"); }
            else
            {
                var r = go.GetComponent<MeshRenderer>();
                var orig = r.sharedMaterials;
                L("orig lm=" + r.lightmapIndex + " probe=" + r.lightProbeUsage + " subs=" + orig.Length);
                Vector3 cam = new Vector3(-4.92f, 1.32f, -0.58f);
                Vector3 look = new Vector3(-5.79f, 1.10f, -1.24f);
                Shot("mic_ab_A_orig", cam, look);
                var sets = new List<Material[]>();
                foreach (float k in new[] { 0.60f, 1.10f, 1.80f })
                {
                    var s = MakeLitSet(r, k);
                    sets.Add(s);
                    r.sharedMaterials = s;
                    Shot("mic_ab_B_" + k.ToString("F2"), cam, look);
                }
                r.sharedMaterials = orig;
                foreach (var s in sets) foreach (var m in s) UnityEngine.Object.DestroyImmediate(m);
                L("RESTORED");
            }
        }
        catch (Exception e) { L("ERR " + e); }
        File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[412] done -> " + LOG);
    }
}
