using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Lab_BSL2 static batching setup / audit.
// Only changes BatchingStatic flags and platform switch. Does not touch GI flags or lightmaps.
public static class StaticBatchingSetup
{
    const string VisualPath = "Lab_BSL2_Model/Visual";
    static StringBuilder SB;

    static string LogPath
    {
        get { return Path.Combine(Application.dataPath, "../Temp/static_batching_log.txt"); }
    }

    static void L(string s) { SB.AppendLine(s); }

    static void Flush()
    {
        try { File.WriteAllText(LogPath, SB.ToString(), new UTF8Encoding(false)); } catch { }
        Debug.Log("[StaticBatching]\n" + SB);
    }

    static SerializedProperty FindBatchingEntry(SerializedObject so, string buildTarget)
    {
        var arr = so.FindProperty("m_BuildTargetBatching");
        if (arr == null || !arr.isArray) return null;
        for (int i = 0; i < arr.arraySize; i++)
        {
            var e = arr.GetArrayElementAtIndex(i);
            var t = e.FindPropertyRelative("m_BuildTarget");
            if (t != null && t.stringValue == buildTarget) return e;
        }
        return null;
    }

    static bool GetPlatformStaticBatching(string buildTarget)
    {
        try
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return false;
            var so = new SerializedObject(assets[0]);
            var e = FindBatchingEntry(so, buildTarget);
            if (e == null) return false;
            var p = e.FindPropertyRelative("m_StaticBatching");
            if (p == null) return false;
            return p.propertyType == SerializedPropertyType.Boolean ? p.boolValue : p.intValue != 0;
        }
        catch { return false; }
    }

    static void SetPlatformStaticBatching(string buildTarget, bool value)
    {
        try
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var e = FindBatchingEntry(so, buildTarget);
            if (e == null) return;
            var p = e.FindPropertyRelative("m_StaticBatching");
            if (p == null) return;
            if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = value;
            else p.intValue = value ? 1 : 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(assets[0]);
        }
        catch { }
    }

    static bool IsActive(MeshRenderer r)
    {
        return r != null && r.enabled && r.gameObject.activeInHierarchy && r.gameObject.scene.IsValid();
    }

    [MenuItem("Tools/Optimization/BSL2/0 Audit Static Batching")]
    public static void Audit()
    {
        SB = new StringBuilder();
        try { AuditInternal(); }
        catch (Exception e) { L("AUDIT ERROR: " + e); }
        Flush();
    }

    static void AuditInternal()
    {
        var scene = SceneManager.GetActiveScene();
        L("scene=" + scene.name + " path=" + scene.path + " playing=" + EditorApplication.isPlaying);
        bool webglSB = GetPlatformStaticBatching("WebGL");
        bool standaloneSB = GetPlatformStaticBatching("Standalone");
        L("PlayerSettings StaticBatching: WebGL=" + webglSB + " StandaloneWin64=" + standaloneSB);

        var visual = GameObject.Find(VisualPath);
        if (visual == null) { L("no " + VisualPath); return; }

        var all = visual.GetComponentsInChildren<MeshRenderer>(true);
        int allCount = all.Length;
        int active = 0, inactiveOrDisabled = 0;
        int withGI = 0, withBatch = 0, withOccludee = 0, zeroFlags = 0;
        int noMesh = 0, unreadable = 0, multiMat = 0;
        int animators = visual.GetComponentsInChildren<Animator>(true).Length;
        int skinned = visual.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length;
        long totalTris = 0;
        var matCount = new Dictionary<string, int>();
        var matTris = new Dictionary<string, long>();
        var groupCount = new Dictionary<string, int>();
        var groupTris = new Dictionary<string, long>();
        var groupNames = new Dictionary<string, List<string>>();
        var uniqueMats = new HashSet<int>();
        var uniqueMeshes = new HashSet<int>();
        int submeshTotal = 0;
        int lightmappedRenderers = 0;

        foreach (var r in all)
        {
            if (!IsActive(r)) { inactiveOrDisabled++; continue; }
            active++;
            var go = r.gameObject;
            var fl = GameObjectUtility.GetStaticEditorFlags(go);
            if ((fl & StaticEditorFlags.ContributeGI) != 0) withGI++;
            if ((fl & StaticEditorFlags.BatchingStatic) != 0) withBatch++;
            if ((fl & StaticEditorFlags.OccludeeStatic) != 0) withOccludee++;
            if (fl == 0) zeroFlags++;

            var mf = go.GetComponent<MeshFilter>();
            var mesh = mf != null ? mf.sharedMesh : null;
            if (mesh == null) { noMesh++; continue; }
            uniqueMeshes.Add(mesh.GetInstanceID());
            if (!mesh.isReadable) unreadable++;
            if (r.sharedMaterials.Length > 1) multiMat++;
            totalTris += (long)mesh.triangles.Length / 3;
            int lmIndex = r.lightmapIndex;
            if (lmIndex >= 0) lightmappedRenderers++;

            var mats = r.sharedMaterials;
            if (mats.Length == 0) mats = new[] { (Material)null };
            int subCount = mesh.subMeshCount;
            for (int s = 0; s < mats.Length; s++)
            {
                var m = mats[s];
                string mname = m != null ? m.name : "<null>";
                uniqueMats.Add(m != null ? m.GetInstanceID() : 0);
                long tris = (s < subCount) ? (long)mesh.GetIndexCount(s) / 3 : 0;
                submeshTotal++;

                int c;
                long t;
                matCount[mname] = matCount.TryGetValue(mname, out c) ? c + 1 : 1;
                matTris[mname] = matTris.TryGetValue(mname, out t) ? t + tris : tris;

                string gk = mname + " | LM#" + lmIndex;
                groupCount[gk] = groupCount.TryGetValue(gk, out c) ? c + 1 : 1;
                groupTris[gk] = groupTris.TryGetValue(gk, out t) ? t + tris : tris;
                if (!groupNames.ContainsKey(gk)) groupNames[gk] = new List<string>();
                if (groupNames[gk].Count < 6) groupNames[gk].Add(go.name);
            }
        }

        L("MeshRenderers: total=" + allCount + " active=" + active + " inactiveOrDisabled=" + inactiveOrDisabled);
        L("flags: ContributeGI=" + withGI + " BatchingStatic=" + withBatch + " OccludeeStatic=" + withOccludee + " zeroFlags=" + zeroFlags);
        L("Animators=" + animators + " SkinnedMeshRenderers=" + skinned + " multiMaterialRenderers=" + multiMat);
        L("meshes: noMesh=" + noMesh + " unreadableMeshes=" + unreadable + " uniqueMeshes=" + uniqueMeshes.Count + " uniqueMaterials=" + uniqueMats.Count + " submeshSlots=" + submeshTotal);
        L("totalTrisOnce=" + totalTris + " lightmappedRenderers=" + lightmappedRenderers);
        L("ESTIMATE draw-call groups:");
        L("  no batching = " + submeshTotal + " submesh draws");
        L("  batched by material only = " + matCount.Count);
        L("  batched by material + lightmapIndex = " + groupCount.Count);

        L("Top material groups (count | material | tris):");
        foreach (var kv in matCount.OrderByDescending(k => matTris[k.Key]).Take(25))
            L("  " + kv.Value.ToString().PadLeft(4) + "x  " + kv.Key + "  tris=" + matTris[kv.Key]);

        L("Top material+LM groups (count | key | tris | sample names):");
        foreach (var kv in groupCount.OrderByDescending(k => groupTris[k.Key]).Take(25))
            L("  " + kv.Value.ToString().PadLeft(4) + "x  " + kv.Key + "  tris=" + groupTris[kv.Key]
                + "  e.g. " + string.Join(",", groupNames[kv.Key].Take(4)));

        int gpuInstOn = 0;
        var matCache = new HashSet<int>();
        foreach (var r in all)
        {
            if (!IsActive(r)) continue;
            foreach (var m in r.sharedMaterials)
            {
                if (m == null || !matCache.Add(m.GetInstanceID())) continue;
                if (m.enableInstancing) gpuInstOn++;
            }
        }
        L("materials enableInstancing=true: " + gpuInstOn + " / " + uniqueMats.Count);
        LogStats("STATS");

        var missing = all.Where(r => IsActive(r) && (GameObjectUtility.GetStaticEditorFlags(r.gameObject) & StaticEditorFlags.BatchingStatic) == 0)
                         .Select(r => r.gameObject.name).Take(20).ToList();
        if (missing.Count > 0) L("active renderers missing BatchingStatic (first 20): " + string.Join(", ", missing));
    }

    [MenuItem("Tools/Optimization/BSL2/1 Enable Static Batching (WebGL + Scene Flags)")]
    public static void EnableStaticBatching()
    {
        SB = new StringBuilder();
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                L("SKIP: in Play mode; stop Play first.");
                Flush();
                return;
            }
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scene/Test/Lab_BSL2.unity")
            {
                L("SKIP: active scene is " + scene.path + " (expected Lab_BSL2.unity)");
                Flush();
                return;
            }
            bool was = GetPlatformStaticBatching("WebGL");
            if (!was)
            {
                SetPlatformStaticBatching("WebGL", true);
                AssetDatabase.SaveAssets();
                L("WebGL static batching: " + was + " -> " + GetPlatformStaticBatching("WebGL"));
            }
            else L("WebGL static batching already enabled");

            var visual = GameObject.Find(VisualPath);
            if (visual == null) { L("no " + VisualPath); Flush(); return; }

            int changed = 0, already = 0, skippedInactive = 0, total = 0;
            foreach (var r in visual.GetComponentsInChildren<MeshRenderer>(true))
            {
                total++;
                if (!IsActive(r)) { skippedInactive++; continue; }
                var go = r.gameObject;
                var fl = GameObjectUtility.GetStaticEditorFlags(go);
                if ((fl & StaticEditorFlags.BatchingStatic) != 0) { already++; continue; }
                GameObjectUtility.SetStaticEditorFlags(go, fl | StaticEditorFlags.BatchingStatic);
                changed++;
            }
            L("visual mesh renderers total=" + total + " activeChanged=" + changed + " already=" + already + " inactiveOrDisabledSkipped=" + skippedInactive);

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            L("scene saved=" + saved);
            L("---- post-apply audit ----");
            AuditInternal();
        }
        catch (Exception e) { L("ENABLE ERROR: " + e); }
        Flush();
    }

    [MenuItem("Tools/Optimization/BSL2/2 Rollback Static Batching Flags")]
    public static void RollbackStaticBatching()
    {
        SB = new StringBuilder();
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                L("SKIP: in Play mode");
                Flush();
                return;
            }
            var visual = GameObject.Find(VisualPath);
            if (visual == null) { L("no " + VisualPath); Flush(); return; }
            int changed = 0, skippedInactive = 0;
            foreach (var r in visual.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!IsActive(r)) { skippedInactive++; continue; }
                var go = r.gameObject;
                var fl = GameObjectUtility.GetStaticEditorFlags(go);
                if ((fl & StaticEditorFlags.BatchingStatic) == 0) continue;
                GameObjectUtility.SetStaticEditorFlags(go, fl & ~StaticEditorFlags.BatchingStatic);
                changed++;
            }
            bool was = GetPlatformStaticBatching("WebGL");
            if (was)
            {
                SetPlatformStaticBatching("WebGL", false);
                AssetDatabase.SaveAssets();
            }
            L("removed BatchingStatic from " + changed + " active renderers (skipped " + skippedInactive + "); WebGL flag " + was + " -> " + GetPlatformStaticBatching("WebGL"));
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            L("scene saved");
        }
        catch (Exception e) { L("ROLLBACK ERROR: " + e); }
        Flush();
    }

    [MenuItem("Tools/Optimization/BSL2/4 Count isPartOfStaticBatch")]
    public static void CountStaticBatchMembers()
    {
        SB = new StringBuilder();
        try
        {
            var visual = GameObject.Find(VisualPath);
            if (visual == null) { L("no " + VisualPath); Flush(); return; }
            int totalActive = 0, inBatch = 0, notInBatch = 0;
            var notList = new List<string>();
            foreach (var r in visual.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!IsActive(r)) continue;
                totalActive++;
                bool ip = false;
                try { ip = r.isPartOfStaticBatch; } catch { }
                if (ip) inBatch++;
                else
                {
                    notInBatch++;
                    if (notList.Count < 25)
                    {
                        var mf = r.GetComponent<MeshFilter>();
                        bool readable = mf != null && mf.sharedMesh != null && mf.sharedMesh.isReadable;
                        notList.Add(r.gameObject.name + "(mats=" + r.sharedMaterials.Length + ",readable=" + readable + ")");
                    }
                }
            }
            L("playing=" + EditorApplication.isPlaying + " activeRenderers=" + totalActive + " isPartOfStaticBatch=" + inBatch + " notInBatch=" + notInBatch);
            if (notList.Count > 0) L("not in batch sample: " + string.Join("; ", notList));
            LogStats("STATS");
        }
        catch (Exception e) { L("COUNT ERROR: " + e); }
        Flush();
    }

    [MenuItem("Tools/Optimization/BSL2/3 Log Play Stats")]
    public static void LogPlayStatsMenu()
    {
        SB = new StringBuilder();
        LogStats("STATS");
        Flush();
    }

    static void LogStats(string tag)
    {
        try
        {
            Type t = Type.GetType("UnityEditorInternal.UnityStats, UnityEditor");
            if (t == null) t = Type.GetType("UnityEditorInternal.UnityStats, UnityEditor.CoreModule");
            if (t == null)
            {
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    var cand = asm.GetType("UnityEditorInternal.UnityStats") ?? asm.GetType("UnityEditor.UnityStats");
                    if (cand != null) { t = cand; break; }
                }
            }
            if (t == null) { L(tag + ": UnityStats type not found"); return; }
            var parts = new List<string>();
            foreach (var pn in new[] { "drawCalls", "batches", "setPassCalls", "triangles", "vertices", "renderers" })
            {
                var p = t.GetProperty(pn, BindingFlags.Public | BindingFlags.Static);
                if (p != null)
                {
                    try { parts.Add(pn + "=" + p.GetValue(null, null)); } catch { }
                }
            }
            L(tag + ": " + string.Join(" ", parts));
        }
        catch (Exception e) { L(tag + " ERROR: " + e.Message); }
    }
}
