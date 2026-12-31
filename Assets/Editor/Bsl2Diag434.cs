using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Bsl2Diag434
{
    const string LOG = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/bsl2_diag434.txt";
    const string SHOTS = "D:/WorkBuddyProjects/虚仿-遗传学实验虚拟仿真实验/建模/过程文件/lab_models/work/shots/furniture_20261231";

    static void Shot(string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("Diag434Cam");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = fov; cam.nearClipPlane = 0.01f; cam.farClipPlane = 100f;
        cam.transform.position = pos; cam.transform.LookAt(look);
        var ucd = go.AddComponent<UniversalAdditionalCameraData>(); ucd.renderPostProcessing = false;
        var rt = new RenderTexture(1200, 800, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4;
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1200, 800, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1200, 800), 0, 0); tex.Apply();
        File.WriteAllBytes(Path.Combine(SHOTS, name + ".png"), tex.EncodeToPNG());
        RenderTexture.active = null; cam.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go);
    }

    [MenuItem("Tools/Art/BSL2/434 Plug Transform Inspect")]
    static void Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine("== 434 " + DateTime.Now.ToString("s"));
        var bt = GameObject.Find("培养架/CultureRack_Bottles/CultureBottle_01");
        var pt = bt.transform.Find("CottonPlug");
        var pr = pt.GetComponent<MeshRenderer>();
        var mf = pt.GetComponent<MeshFilter>();
        sb.AppendLine("BT scale=" + bt.transform.localScale + " lossy=" + bt.transform.lossyScale);
        sb.AppendLine("PT localPos=" + pt.localPosition + " localRot=" + pt.localRotation.eulerAngles
            + " localScale=" + pt.localScale + " lossy=" + pt.lossyScale + " worldPos=" + pt.position);
        sb.AppendLine("PT mesh=" + mf.sharedMesh.name + " bounds=" + mf.sharedMesh.bounds
            + " mat=" + pr.sharedMaterials[0].name + " enabled=" + pr.enabled);
        sb.AppendLine("PT rbounds=" + pr.bounds + " min=" + pr.bounds.min + " max=" + pr.bounds.max);
        var br = bt.GetComponent<MeshRenderer>();
        sb.AppendLine("BT rbounds=" + br.bounds + " min=" + br.bounds.min + " max=" + br.bounds.max);
        var obs = GameObject.Find("Group_观察台/麻醉瓶/Obs_CottonPlug");
        sb.AppendLine("OBS localRot=" + obs.transform.localRotation.eulerAngles + " localScale=" + obs.transform.localScale
            + " lossy=" + obs.transform.lossyScale + " bounds=" + obs.GetComponent<MeshRenderer>().bounds);
        File.WriteAllText(LOG, sb.ToString(), Encoding.UTF8);
        Selection.activeObject = null;
        Shot("plug_434_single", new Vector3(1.45f, 1.22f, 0.48f), new Vector3(1.253f, 1.08f, 0.347f), 26f);
        Debug.Log("[Bsl2Diag434] done");
    }
}
