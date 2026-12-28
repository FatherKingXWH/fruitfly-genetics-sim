using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// 诊断（2026-12-27 23:20）：
//  1) 显微镜 E36 / E13 的全部材质（用户截图里"用这个材质"的对象）
//  2) 场景内所有玻璃类材质 + 使用它们的 Renderer（含安全柜视窗、大窗）
//  3) 灯光清单 + LightingSettings 关键参数
//  4) Shell（墙/天花/灯槽）对象与光照贴图设置
public static class Bsl2Diag90
{
    const string LOG = @"D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag90.txt";
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static string Path(Transform t)
    {
        var parts = new List<string>();
        while (t != null) { parts.Insert(0, t.name); t = t.parent; }
        return string.Join("/", parts.ToArray());
    }

    static void DumpMat(Material m, string indent)
    {
        if (m == null) { L(indent + "(null material)"); return; }
        L(indent + "MAT " + m.name + " | shader=" + (m.shader != null ? m.shader.name : "null")
            + " | queue=" + m.renderQueue
            + " | asset=" + AssetDatabase.GetAssetPath(m));
        L(indent + "  keywords=[" + string.Join(",", m.shaderKeywords) + "]"
            + " giFlags=" + m.globalIlluminationFlags
            + " doubleSidedGI=" + m.doubleSidedGI);
        if (m.shader == null) return;
        int n = ShaderUtil.GetPropertyCount(m.shader);
        for (int i = 0; i < n; i++)
        {
            string pn = ShaderUtil.GetPropertyName(m.shader, i);
            var pt = ShaderUtil.GetPropertyType(m.shader, i);
            if (!m.HasProperty(pn)) continue;
            string v;
            switch (pt)
            {
                case ShaderUtil.ShaderPropertyType.Color: v = m.GetColor(pn).ToString("F3"); break;
                case ShaderUtil.ShaderPropertyType.Vector: v = m.GetVector(pn).ToString("F3"); break;
                case ShaderUtil.ShaderPropertyType.Float:
                case ShaderUtil.ShaderPropertyType.Range: v = m.GetFloat(pn).ToString("F3"); break;
                case ShaderUtil.ShaderPropertyType.TexEnv:
                    var t = m.GetTexture(pn);
                    v = t == null ? "none" : t.name + " (" + AssetDatabase.GetAssetPath(t) + ")";
                    break;
                default: v = "?"; break;
            }
            L(indent + "    " + pn + " = " + v);
        }
    }

    static void DumpRenderer(MeshRenderer r, string indent)
    {
        var mf = r.GetComponent<MeshFilter>();
        var mesh = mf != null ? mf.sharedMesh : null;
        L(indent + "RENDERER " + Path(r.transform)
            + " | enabled=" + r.enabled + " activeInHierarchy=" + r.gameObject.activeInHierarchy
            + " | shadow=" + r.shadowCastingMode + " recvShadow=" + r.receiveShadows
            + " | lightProbe=" + r.lightProbeUsage + " reflProbe=" + r.reflectionProbeUsage
            + " | lightmapIndex=" + r.lightmapIndex + " scaleInLightmap=" + r.scaleInLightmap
            + " | receiveGI=" + r.receiveGI
            + " | staticFlags=" + GameObjectUtility.GetStaticEditorFlags(r.gameObject));
        if (mesh != null)
            L(indent + "  mesh=" + mesh.name + " subMeshes=" + mesh.subMeshCount + " verts=" + mesh.vertexCount
                + " uv2=" + (mesh.uv2 != null ? mesh.uv2.Length.ToString() : "none")
                + " bounds=" + mesh.bounds.ToString("F2"));
        var mats = r.sharedMaterials;
        for (int i = 0; i < mats.Length; i++)
            L(indent + "  slot[" + i + "] = " + (mats[i] != null ? mats[i].name : "null"));
    }

    static object GetProp(object o, string n)
    {
        if (o == null) return null;
        var t = o.GetType();
        var p = t.GetProperty(n, BindingFlags.Public | BindingFlags.Instance);
        if (p != null) return p.GetValue(o, null);
        var f = t.GetField(n, BindingFlags.Public | BindingFlags.Instance);
        return f != null ? f.GetValue(o) : null;
    }

    [MenuItem("Tools/Art/BSL2/90 Diag Materials/Glass/Lights")]
    public static void Run()
    {
        sb.Length = 0;
        try
        {
            var scene = SceneManager.GetActiveScene();
            L("== scene=" + scene.path + " time=" + DateTime.Now.ToString("s"));

            var all = UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true);

            // ---- 1) 显微镜 ----
            L("");
            L("########## 1) MICROSCOPES ##########");
            foreach (var r in all)
            {
                string p = Path(r.transform);
                if (p.IndexOf("Microscope", StringComparison.OrdinalIgnoreCase) < 0) continue;
                DumpRenderer(r, "  ");
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) DumpMat(mats[i], "    ");
            }

            // ---- 2) 玻璃 ----
            L("");
            L("########## 2) GLASS RENDERERS ##########");
            var glassMats = new HashSet<string>();
            foreach (var r in all)
            {
                var mats = r.sharedMaterials;
                bool isGlass = false;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && mats[i].name.IndexOf("glass", StringComparison.OrdinalIgnoreCase) >= 0) isGlass = true;
                string pn = Path(r.transform);
                if (!isGlass && pn.IndexOf("Glass", StringComparison.OrdinalIgnoreCase) < 0) continue;
                DumpRenderer(r, "  ");
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    if (mats[i].name.IndexOf("glass", StringComparison.OrdinalIgnoreCase) >= 0) glassMats.Add(mats[i].name);
                }
            }
            L("");
            L("---- unique glass materials ----");
            var dumped = new HashSet<string>();
            foreach (var r in all)
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    if (m.name.IndexOf("glass", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    if (!dumped.Add(m.name)) continue;
                    DumpMat(m, "  ");
                }
            }

            // ---- 3) 灯光 ----
            L("");
            L("########## 3) LIGHTS ##########");
            int cnt = 0;
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
            {
                cnt++;
                string bsa = "?";
                try { var so = new SerializedObject(l); var sp = so.FindProperty("m_BakedShadowAngle"); if (sp != null) bsa = sp.floatValue.ToString("F1"); } catch { }
                L("  " + Path(l.transform) + " | type=" + l.type + " mode=" + l.lightmapBakeType
                    + " I=" + l.intensity.ToString("F2") + " range=" + l.range.ToString("F2")
                    + " spot=" + l.spotAngle.ToString("F0") + "/" + l.innerSpotAngle.ToString("F0")
                    + " shadow=" + l.shadows + " bakedShadowAngle=" + bsa
                    + " indirect=" + l.bounceIntensity.ToString("F2")
                    + " cullingMask=" + l.cullingMask
                    + " pos=" + l.transform.position.ToString("F2")
                    + " enabled=" + l.enabled + " active=" + l.gameObject.activeInHierarchy);
            }
            L("  lightCount=" + cnt);

            L("");
            L("---- LightingSettings ----");
            var ls = Lightmapping.lightingSettings;
            if (ls != null)
            {
                L("  asset=" + AssetDatabase.GetAssetPath(ls));
                string[] keys = { "lightmapper", "lightmapResolution", "lightmapMaxSize", "lightmapPadding", "lightmapCompression",
                    "directSampleCount", "indirectSampleCount", "environmentSampleCount", "maxBounces", "minBounces",
                    "indirectScale", "albedoBoost", "ao", "aoMaxDistance", "aoExponentDirect", "aoExponentIndirect",
                    "compAOExponent", "compAOExponentDirect", "denoiserTypeDirect", "denoiserTypeIndirect",
                    "filterType", "filteringDirect", "filteringIndirect", "filteringAO", "environmentImportanceSampling",
                    "directionalMode", "lightmapParamaters", "autoGenerate", "useShadowmask", "mixedBakeMode" };
                foreach (var k in keys)
                {
                    object v = GetProp(ls, k);
                    if (v != null) L("  " + k + " = " + v);
                }
            }
            else L("  (no LightingSettings)");

            L("");
            L("---- Lightmaps ----");
            var lms = LightmapSettings.lightmaps;
            L("  count=" + (lms != null ? lms.Length : 0));
            if (lms != null)
                for (int i = 0; i < lms.Length; i++)
                    L("  [" + i + "] " + (lms[i].lightmapColor != null ? lms[i].lightmapColor.name + " " + lms[i].lightmapColor.width + "x" + lms[i].lightmapColor.height + " fmt=" + lms[i].lightmapColor.format : "null")
                        + " | dir=" + (lms[i].lightmapDir != null ? lms[i].lightmapDir.name : "null"));

            L("");
            L("---- Environment / ambient ----");
            L("  ambientMode=" + RenderSettings.ambientMode + " ambientLight=" + RenderSettings.ambientLight
                + " ambientIntensity=" + RenderSettings.ambientIntensity
                + " reflectionBounces=" + RenderSettings.reflectionBounces
                + " defaultReflectionMode=" + RenderSettings.defaultReflectionMode);

            // ---- 4) Shell ----
            L("");
            L("########## 4) SHELL (walls / ceiling / coves) ##########");
            foreach (var r in all)
            {
                string p = Path(r.transform);
                if (p.IndexOf("/Shell/", StringComparison.OrdinalIgnoreCase) < 0) continue;
                DumpRenderer(r, "  ");
            }
            L("");
            L("---- Shell materials ----");
            var sd = new HashSet<string>();
            foreach (var r in all)
            {
                string p = Path(r.transform);
                if (p.IndexOf("/Shell/", StringComparison.OrdinalIgnoreCase) < 0) continue;
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    if (!sd.Add(m.name)) continue;
                    DumpMat(m, "  ");
                }
            }

            // ---- 5) 反射探针 ----
            L("");
            L("########## 5) REFLECTION PROBES ##########");
            foreach (var p in UnityEngine.Object.FindObjectsOfType<ReflectionProbe>(true))
            {
                L("  " + Path(p.transform) + " | mode=" + p.mode + " size=" + p.size.ToString("F1")
                    + " boxProj=" + p.boxProjection + " importance=" + p.importance
                    + " intensity=" + p.intensity + " blendDist=" + p.blendDistance
                    + " res=" + p.resolution + " hdr=" + p.hdr
                    + " customBaked=" + (p.customBakedTexture != null ? p.customBakedTexture.name : "null")
                    + " baked=" + (p.bakedTexture != null ? p.bakedTexture.name : "null")
                    + " cullingMask=" + p.cullingMask);
            }

            // ---- 6) 后处理 Profile ----
            L("");
            L("########## 6) POST PROFILE ##########");
            var prof = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>("Assets/Resources/URP_LabPostProfile.asset");
            if (prof != null)
            {
                foreach (var c in prof.components)
                {
                    L("  component=" + c.GetType().Name + " active=" + c.active);
                    var so = new SerializedObject(c);
                    var it = so.GetIterator();
                    bool enter = true;
                    while (it.NextVisible(enter))
                    {
                        enter = false;
                        if (it.propertyType == SerializedPropertyType.Float || it.propertyType == SerializedPropertyType.Integer)
                            L("      " + it.propertyPath + " = " + (it.propertyType == SerializedPropertyType.Float ? it.floatValue.ToString("F3") : it.intValue.ToString()));
                        else if (it.propertyType == SerializedPropertyType.Boolean)
                            L("      " + it.propertyPath + " = " + it.boolValue);
                    }
                }
            }
            else L("  profile missing");
        }
        catch (Exception e) { L("ERR " + e); }
        try { File.WriteAllText(LOG, sb.ToString(), new UTF8Encoding(false)); } catch { }
        Debug.Log("[Bsl2Diag90] written " + LOG);
    }
}
