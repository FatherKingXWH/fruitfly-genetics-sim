#if UNITY_EDITOR
// ============================================================================
//  AiBridge - Unity 2019.4 兼容的编辑器桥接（零第三方依赖，单文件）
//  监听 127.0.0.1:7777（占用则自动 +100），一行 JSON 请求 / 一行 JSON 响应。
//  实际端口写入 Temp/ai_bridge_port.txt，方便客户端发现。
//  删除本文件即可完全移除，不影响任何运行时代码。
// ============================================================================
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SK.Framework;

namespace AiBridge
{
    [InitializeOnLoad]
    public static class AiBridgeServer
    {
        // ---------------- 生命周期 ----------------
        static TcpListener _listener;
        static Thread _thread;
        static volatile bool _running;
        static int _port = -1;
        static readonly ConcurrentQueue<Pending> _queue = new ConcurrentQueue<Pending>();
        static readonly List<LogEntry> _logs = new List<LogEntry>();
        const int MaxLogs = 800;

        class Pending
        {
            public string Request;
            public string Response;
            public readonly ManualResetEventSlim Done = new ManualResetEventSlim(false);
        }

        public class LogEntry
        {
            public string type;
            public string message;
            public string stack;
            public string time;
        }

        static AiBridgeServer()
        {
            try
            {
                Application.logMessageReceived += OnLog;
                EditorApplication.update += Pump;
                EditorApplication.quitting += Stop;
                AssemblyReloadEvents.beforeAssemblyReload += Stop;
                EditorApplication.delayCall += Start;
            }
            catch (Exception e)
            {
                Debug.LogError("[AiBridge] init failed: " + e);
            }
        }

        static void OnLog(string condition, string stackTrace, LogType type)
        {
            lock (_logs)
            {
                _logs.Add(new LogEntry
                {
                    type = type.ToString(),
                    message = condition,
                    stack = type == LogType.Log ? null : stackTrace,
                    time = DateTime.Now.ToString("HH:mm:ss")
                });
                if (_logs.Count > MaxLogs) _logs.RemoveRange(0, _logs.Count - MaxLogs);
            }
        }

        static void Start()
        {
            if (_running) return;
            int p = 7777;
            for (int i = 0; i < 12; i++)
            {
                try
                {
                    var l = new TcpListener(IPAddress.Loopback, p);
                    l.Start();
                    _listener = l;
                    _port = p;
                    break;
                }
                catch
                {
                    p += 100;
                }
            }
            if (_listener == null)
            {
                Debug.LogError("[AiBridge] no free port 7777-8877");
                return;
            }
            _running = true;
            _thread = new Thread(AcceptLoop) { IsBackground = true, Name = "AiBridge" };
            _thread.Start();
            try
            {
                Directory.CreateDirectory(Path.Combine(Dir, "Temp"));
                File.WriteAllText(Path.Combine(Dir, "Temp/ai_bridge_port.txt"), _port.ToString());
            }
            catch { }
            Debug.Log("[AiBridge] listening on 127.0.0.1:" + _port);
        }

        static void Stop()
        {
            _running = false;
            try { if (_listener != null) _listener.Stop(); } catch { }
            _listener = null;
        }

        static string Dir { get { return Directory.GetParent(Application.dataPath).FullName; } }

        static void AcceptLoop()
        {
            while (_running)
            {
                try
                {
                    var client = _listener.AcceptTcpClient();
                    ThreadPool.QueueUserWorkItem(_ => Serve(client));
                }
                catch (SocketException)
                {
                    if (!_running) return;
                }
                catch (ObjectDisposedException) { return; }
                catch (Exception e)
                {
                    Debug.LogWarning("[AiBridge] accept: " + e.Message);
                }
            }
        }

        static void Serve(object state)
        {
            var client = (TcpClient)state;
            try
            {
                client.NoDelay = true;
                using (var ns = client.GetStream())
                using (var reader = new StreamReader(ns, new UTF8Encoding(false)))
                using (var writer = new StreamWriter(ns, new UTF8Encoding(false)) { AutoFlush = true })
                {
                    string line = reader.ReadLine();
                    if (string.IsNullOrEmpty(line)) return;
                    var pending = new Pending { Request = line };
                    _queue.Enqueue(pending);
                    if (!pending.Done.Wait(20000))
                    {
                        writer.WriteLine("{\"ok\":false,\"error\":\"timeout waiting for main thread\"}");
                        return;
                    }
                    writer.WriteLine(pending.Response ?? "{}");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AiBridge] serve: " + e.Message);
            }
            finally
            {
                try { client.Close(); } catch { }
            }
        }

        static void Pump()
        {
            // 兜底：编译/reload 后 delayCall 可能不触发，这里每帧确保监听在跑
            if (!_running) Start();
            Pending p;
            while (_queue.TryDequeue(out p))
            {
                string resp;
                try { resp = Router.Handle(p.Request); }
                catch (Exception e) { resp = "{\"ok\":false,\"error\":" + J.Q(e.GetType().Name + ": " + e.Message) + "}"; }
                p.Response = resp;
                p.Done.Set();
            }
        }

        public static List<LogEntry> Snapshot(int count, string filterType)
        {
            lock (_logs)
            {
                var res = new List<LogEntry>();
                for (int i = _logs.Count - 1; i >= 0 && res.Count < count; i--)
                {
                    if (!string.IsNullOrEmpty(filterType) && filterType != "all" &&
                        _logs[i].type.IndexOf(filterType, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    res.Add(_logs[i]);
                }
                res.Reverse();
                return res;
            }
        }

        public static void ClearLogs() { lock (_logs) _logs.Clear(); }
    }

    // ---------------- 路由与操作实现 ----------------
    public static class Router
    {
        public static string Handle(string line)
        {
            Dictionary<string, object> req;
            try { req = J.ParseObject(line); }
            catch (Exception e) { return "{\"ok\":false,\"error\":\"bad json: " + J.Esc(e.Message) + "\"}"; }

            string op = J.Str(req, "op", "");
            var a = req;
            switch (op)
            {
                case "ping": return Ok().B("pong", true).S("unity", Application.unityVersion).S("project", Application.productName).End();
                case "state": return State();
                case "menu": return Menu(J.Str(a, "path", ""));
                case "play": EditorApplication.isPlaying = true; return Ok().S("playing", "starting").End();
                case "pause": EditorApplication.isPaused = !EditorApplication.isPaused; return Ok().B("paused", EditorApplication.isPaused).End();
                case "stop": EditorApplication.isPlaying = false; return Ok().S("playing", "stopping").End();
                case "hierarchy": return Hierarchy(J.Str(a, "root", null), J.Int(a, "depth", 3), J.Int(a, "page", 0), J.Int(a, "size", 300), J.Bool(a, "expand", false));
                case "find": return Find(J.Str(a, "name", null), J.Str(a, "component", null), J.Str(a, "tag", null), J.Int(a, "max", 50), J.Bool(a, "activeOnly", false));
                case "inspect": return Inspect(J.Str(a, "path", null), J.Str(a, "component", null));
                case "get": return GetField(J.Str(a, "path", null), J.Str(a, "component", null), J.Str(a, "field", null));
                case "set": return SetField(J.Str(a, "path", null), J.Str(a, "component", null), J.Str(a, "field", null), a.ContainsKey("value") ? a["value"] : null);
                case "invoke": return Invoke(J.Str(a, "path", null), J.Str(a, "component", null), J.Str(a, "method", null), J.Args(a, "args"));
                case "ui": return UiDump(J.Bool(a, "all", false), J.Bool(a, "tmp", true));
                case "click": return Click(J.Str(a, "path", null), J.Str(a, "text", null), J.Float(a, "x", float.NaN), J.Float(a, "y", float.NaN));
                case "input": return SetInput(J.Str(a, "path", null), J.Int(a, "index", -1), J.Str(a, "value", ""));
                case "screenshot": return Screenshot(J.Str(a, "path", null), J.Int(a, "size", 0));
                case "console": return Console(J.Int(a, "count", 40), J.Str(a, "type", "all"), J.Bool(a, "clear", false));
                case "assets": return Assets(J.Str(a, "pattern", "*"), J.Int(a, "max", 200));
                case "read": return ReadFile(J.Str(a, "path", ""), J.Int(a, "maxBytes", 20000));
                case "write": return WriteFile(J.Str(a, "path", ""), J.Str(a, "content", ""));
                case "select": return Select(J.Str(a, "path", null));
                case "scenes": return Scenes();
                default: return "{\"ok\":false,\"error\":" + J.Q("unknown op: " + op) + "}";
            }
        }

        // ---- 基础 ----
        static string State()
        {
            var sc = SceneManager.GetActiveScene();
            var b = Ok();
            b.B("playing", EditorApplication.isPlaying).B("paused", EditorApplication.isPaused)
             .B("compiling", EditorApplication.isCompiling).B("updating", EditorApplication.isUpdating)
             .S("scene", sc.name).S("scenePath", sc.path).S("unity", Application.unityVersion)
             .S("project", Application.productName).S("dataPath", Application.dataPath)
             .S("platform", EditorUserBuildSettings.activeBuildTarget.ToString())
             .I("frame", Time.frameCount).F("time", Time.realtimeSinceStartup)
             .S("resolution", Screen.width + "x" + Screen.height);
            return b.End();
        }

        static string Scenes()
        {
            var b = Ok();
            var arr = new List<string>();
            foreach (var s in EditorBuildSettings.scenes) arr.Add(J.Obj("path", J.Q(s.path), "enabled", s.enabled ? "true" : "false"));
            b.Raw("scenes", "[" + string.Join(",", arr.ToArray()) + "]");
            b.S("active", SceneManager.GetActiveScene().path);
            return b.End();
        }

        static string Menu(string path)
        {
            if (string.IsNullOrEmpty(path)) return Err("path required");
            bool ok = EditorApplication.ExecuteMenuItem(path);
            return Ok().B("executed", ok).S("path", path).End();
        }

        // ---- 场景查询 ----
        static GameObject FindOne(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            var go = GameObject.Find(path);
            if (go != null) return go;
            // 支持层级路径 "Canvas/Panel/Btn"
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (t == null || EditorUtility.IsPersistent(t)) continue;
                if (HierPath(t) == path) return t.gameObject;
            }
            // 退化：按名字
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (t == null || EditorUtility.IsPersistent(t)) continue;
                if (t.name == path) return t.gameObject;
            }
            return null;
        }

        static string HierPath(Transform t)
        {
            var sb = new StringBuilder(t.name);
            var p = t.parent;
            while (p != null) { sb.Insert(0, p.name + "/"); p = p.parent; }
            return sb.ToString();
        }

        static string Hierarchy(string rootPath, int depth, int page, int size, bool expandComp)
        {
            var roots = new List<Transform>();
            var root = string.IsNullOrEmpty(rootPath) ? null : GameObject.Find(rootPath);
            if (root != null) roots.Add(root.transform);
            else
            {
                var sc = SceneManager.GetActiveScene();
                foreach (var go in sc.GetRootGameObjects()) roots.Add(go.transform);
            }
            var flat = new List<string>();
            foreach (var r in roots) Walk(r, 0, depth, flat, expandComp);
            int total = flat.Count;
            int start = Math.Max(0, page * size);
            var slice = new List<string>();
            for (int i = start; i < flat.Count && i < start + size; i++) slice.Add(flat[i]);
            var b = Ok();
            b.I("total", total).I("page", page).I("size", size);
            b.Raw("nodes", "[" + string.Join(",", slice.ToArray()) + "]");
            return b.End();
        }

        static void Walk(Transform t, int lvl, int maxDepth, List<string> outp, bool withComp)
        {
            outp.Add(J.Obj(
                "path", J.Q(HierPath(t)),
                "name", J.Q(t.name),
                "depth", lvl.ToString(),
                "active", t.gameObject.activeSelf ? "true" : "false",
                "components", withComp ? CompList(t.gameObject) : "null"
            ));
            if (lvl >= maxDepth) return;
            for (int i = 0; i < t.childCount; i++) Walk(t.GetChild(i), lvl + 1, maxDepth, outp, withComp);
        }

        static string CompList(GameObject go)
        {
            var arr = new List<string>();
            foreach (var c in go.GetComponents<Component>())
                arr.Add(J.Q(c == null ? "<missing>" : c.GetType().Name));
            return "[" + string.Join(",", arr.ToArray()) + "]";
        }

        static string Find(string name, string component, string tag, int max, bool activeOnly)
        {
            var results = new List<string>();
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (t == null || EditorUtility.IsPersistent(t)) continue;
                var go = t.gameObject;
                if (activeOnly && !go.activeInHierarchy) continue;
                if (!string.IsNullOrEmpty(name) && go.name.IndexOf(name, StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (!string.IsNullOrEmpty(tag))
                {
                    try { if (!go.CompareTag(tag)) continue; } catch { continue; }
                }
                if (!string.IsNullOrEmpty(component))
                {
                    bool has = false;
                    foreach (var c in go.GetComponents<Component>())
                        if (c != null && c.GetType().Name.IndexOf(component, StringComparison.OrdinalIgnoreCase) >= 0) { has = true; break; }
                    if (!has) continue;
                }
                results.Add(J.Obj("path", J.Q(HierPath(t)), "active", go.activeInHierarchy ? "true" : "false",
                    "components", CompList(go), "instanceId", go.GetInstanceID().ToString()));
                if (results.Count >= max) break;
            }
            var b = Ok();
            b.I("count", results.Count);
            b.Raw("items", "[" + string.Join(",", results.ToArray()) + "]");
            return b.End();
        }

        static Component Pick(GameObject go, string component)
        {
            var comps = go.GetComponents<Component>();
            if (string.IsNullOrEmpty(component))
            {
                foreach (var c in comps)
                {
                    if (c == null) continue;
                    if (c is MonoBehaviour) return c;
                }
                return comps.Length > 0 ? comps[0] : null;
            }
            foreach (var c in comps)
                if (c != null && string.Equals(c.GetType().Name, component, StringComparison.OrdinalIgnoreCase)) return c;
            foreach (var c in comps)
                if (c != null && c.GetType().Name.IndexOf(component, StringComparison.OrdinalIgnoreCase) >= 0) return c;
            return null;
        }

        static string Inspect(string path, string component)
        {
            var go = FindOne(path);
            if (go == null) return Err("not found: " + path);
            var comps = new List<string>();
            foreach (var c in go.GetComponents<Component>())
            {
                if (c == null) { comps.Add(J.Obj("type", J.Q("<missing>"), "fields", "[]")); continue; }
                var fields = new List<string>();
                try
                {
                    var so = new SerializedObject(c);
                    var it = so.GetIterator();
                    bool enter = true;
                    while (it.NextVisible(enter))
                    {
                        enter = false;
                        string v;
                        try
                        {
                            switch (it.propertyType)
                            {
                                case SerializedPropertyType.ObjectReference:
                                    v = it.objectReferenceValue == null ? "null" : it.objectReferenceValue.GetType().Name + ":" + it.objectReferenceValue.name;
                                    break;
                                case SerializedPropertyType.Vector3: v = it.vector3Value.ToString(); break;
                                case SerializedPropertyType.Vector2: v = it.vector2Value.ToString(); break;
                                case SerializedPropertyType.Color: v = it.colorValue.ToString(); break;
                                case SerializedPropertyType.Boolean: v = it.boolValue.ToString(); break;
                                case SerializedPropertyType.Integer: v = it.intValue.ToString(); break;
                                case SerializedPropertyType.Float: v = it.floatValue.ToString("0.####"); break;
                                case SerializedPropertyType.Enum: v = it.enumNames != null && it.enumValueIndex >= 0 && it.enumValueIndex < it.enumNames.Length ? it.enumNames[it.enumValueIndex] : it.intValue.ToString(); break;
                                case SerializedPropertyType.String: v = it.stringValue; break;
                                default: v = it.propertyType.ToString(); break;
                            }
                        }
                        catch { v = "<err>"; }
                        fields.Add(J.Obj("name", J.Q(it.propertyPath), "value", J.Q(v)));
                        if (fields.Count > 80) break;
                    }
                }
                catch { }
                comps.Add(J.Obj("type", J.Q(c.GetType().Name), "fields", "[" + string.Join(",", fields.ToArray()) + "]"));
            }
            var b = Ok();
            b.S("path", HierPath(go.transform)).S("active", go.activeInHierarchy.ToString());
            b.Raw("components", "[" + string.Join(",", comps.ToArray()) + "]");
            return b.End();
        }

        // ---- 字段读写（反射，支持 a.b.c 路径）----
        static object GetMember(object obj, string fieldPath)
        {
            object cur = obj;
            foreach (var part in fieldPath.Split('.'))
            {
                if (cur == null) return null;
                var t = cur.GetType();
                var f = t.GetField(part, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (f != null) { cur = f.GetValue(cur); continue; }
                var p = t.GetProperty(part, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (p != null && p.CanRead) { cur = p.GetValue(cur, null); continue; }
                return null;
            }
            return cur;
        }

        static string GetField(string path, string component, string field)
        {
            var go = FindOne(path);
            if (go == null) return Err("not found: " + path);
            var c = Pick(go, component);
            if (c == null) return Err("component not found: " + component);
            var v = GetMember(c, field);
            return Ok().S("path", HierPath(go.transform)).S("component", c.GetType().Name)
                .S("field", field).S("value", v == null ? "null" : v.ToString()).End();
        }

        static string SetField(string path, string component, string field, object value)
        {
            var go = FindOne(path);
            if (go == null) return Err("not found: " + path);
            var c = Pick(go, component);
            if (c == null) return Err("component not found: " + component);
            string[] parts = field.Split('.');
            object target = c;
            for (int i = 0; i < parts.Length - 1; i++)
            {
                target = GetMember(target, parts[i]);
                if (target == null) return Err("path broken at " + parts[i]);
            }
            string last = parts[parts.Length - 1];
            var t = target.GetType();
            var f = t.GetField(last, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            var p = t.GetProperty(last, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            Type vt = f != null ? f.FieldType : (p != null ? p.PropertyType : null);
            if (vt == null) return Err("member not found: " + last);
            object conv = Coerce(value, vt);
            var uo = target as UnityEngine.Object;
            if (uo != null) Undo.RecordObject(uo, "AiBridge set " + field);
            if (f != null) f.SetValue(target, conv); else p.SetValue(target, conv, null);
            if (target is UnityEngine.Object) EditorUtility.SetDirty(target as UnityEngine.Object);
            return Ok().S("set", field).S("value", conv == null ? "null" : conv.ToString()).End();
        }

        static object Coerce(object v, Type t)
        {
            if (v == null) return null;
            string s = v as string;
            if (t == typeof(string)) return s ?? v.ToString();
            if (t == typeof(bool)) { if (v is bool) return v; return s != null && (s == "1" || s.ToLower() == "true"); }
            if (t == typeof(int)) return System.Convert.ToInt32(v, CultureInfo.InvariantCulture);
            if (t == typeof(float)) return System.Convert.ToSingle(v, CultureInfo.InvariantCulture);
            if (t == typeof(double)) return System.Convert.ToDouble(v, CultureInfo.InvariantCulture);
            if (t.IsEnum) return Enum.Parse(t, s, true);
            if (t == typeof(Vector3))
            {
                var p = (s ?? "").Split(',');
                return new Vector3(float.Parse(p[0], CultureInfo.InvariantCulture), float.Parse(p[1], CultureInfo.InvariantCulture), float.Parse(p[2], CultureInfo.InvariantCulture));
            }
            if (t == typeof(Color))
            {
                var p = (s ?? "").Split(',');
                return new Color(float.Parse(p[0], CultureInfo.InvariantCulture), float.Parse(p[1], CultureInfo.InvariantCulture), float.Parse(p[2], CultureInfo.InvariantCulture), p.Length > 3 ? float.Parse(p[3], CultureInfo.InvariantCulture) : 1f);
            }
            return System.Convert.ChangeType(v, t, CultureInfo.InvariantCulture);
        }

        static string Invoke(string path, string component, string method, List<object> args)
        {
            var go = FindOne(path);
            if (go == null) return Err("not found: " + path);
            var c = Pick(go, component);
            if (c == null) return Err("component not found: " + component);
            var t = c.GetType();
            MethodInfo mi = null;
            foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                if (m.Name != method) continue;
                if (m.GetParameters().Length == (args == null ? 0 : args.Count)) { mi = m; break; }
            }
            if (mi == null) return Err("method not found: " + method + "/" + (args == null ? 0 : args.Count) + " args");
            var ps = mi.GetParameters();
            var vals = new object[ps.Length];
            for (int i = 0; i < ps.Length; i++) vals[i] = Coerce(args[i], ps[i].ParameterType);
            var ret = mi.Invoke(c, vals);
            return Ok().S("method", method).S("return", ret == null ? "null" : ret.ToString()).End();
        }

        // ---- UI ----
        static string LabelOf(GameObject go)
        {
            var txt = go.GetComponent<Text>();
            if (txt != null) return txt.text;
            var tmpType = Type.GetType("TMPro.TMP_Text, Unity.TextMeshPro");
            var tmp = tmpType != null ? go.GetComponent(tmpType) : null;
            if (tmp != null)
            {
                var p = tmp.GetType().GetProperty("text");
                if (p != null) return p.GetValue(tmp, null) as string;
            }
            var t2 = go.GetComponentInChildren<Text>();
            if (t2 != null) return t2.text;
            var tmp2 = tmpType != null ? go.GetComponentInChildren(tmpType) : null;
            if (tmp2 != null)
            {
                var p = tmp2.GetType().GetProperty("text");
                if (p != null) return p.GetValue(tmp2, null) as string;
            }
            return null;
        }

        static string UiDump(bool includeInactive, bool tmp)
        {
            var items = new List<string>();
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (t == null || EditorUtility.IsPersistent(t)) continue;
                if (!includeInactive && !t.gameObject.activeInHierarchy) continue;
                string label = null;
                bool interactive = false;
                if (t.GetComponent<Text>() != null) label = t.GetComponent<Text>().text;
                else
                {
                    var ty = Type.GetType("TMPro.TMP_Text, Unity.TextMeshPro");
                    if (tmp && ty != null)
                    {
                        var comp = t.GetComponent(ty);
                        if (comp != null)
                        {
                            var p = ty.GetProperty("text");
                            if (p != null) label = p.GetValue(comp, null) as string;
                        }
                    }
                }
                if (t.GetComponent<Button>() != null || t.GetComponent<InputField>() != null ||
                    t.GetComponent<Toggle>() != null || t.GetComponent<ScrollRect>() != null ||
                    (tmp && Type.GetType("TMPro.TMP_InputField, Unity.TextMeshPro") != null && t.GetComponent(Type.GetType("TMPro.TMP_InputField, Unity.TextMeshPro")) != null))
                    interactive = true;
                if (label == null && !interactive) continue;
                var sb = new StringBuilder();
                sb.Append("{\"path\":").Append(J.Q(HierPath(t)));
                sb.Append(",\"text\":").Append(J.Q(label ?? ""));
                sb.Append(",\"interactive\":").Append(interactive ? "true" : "false");
                var rt = t as RectTransform;
                if (rt != null)
                {
                    var corners = new Vector3[4];
                    rt.GetWorldCorners(corners);
                    var c = (corners[0] + corners[2]) / 2f;
                    var sp = RectTransformUtility.WorldToScreenPoint(null, c);
                    sb.Append(",\"screen\":{\"x\":").Append(J.N(sp.x)).Append(",\"y\":").Append(J.N(sp.y)).Append("}");
                }
                sb.Append("}");
                items.Add(sb.ToString());
            }
            var r = Ok();
            r.I("count", items.Count);
            r.Raw("items", "[" + string.Join(",", items.ToArray()) + "]");
            return r.End();
        }

        static bool PointClick(Vector2 screenPos, out string hitPath)
        {
            hitPath = null;
            var es = EventSystem.current;
            if (es == null) return false;
            var ped = new PointerEventData(es);
            ped.position = screenPos;
            ped.pressPosition = screenPos;
            ped.button = PointerEventData.InputButton.Left;
            ped.clickCount = 1;
            var results = new List<RaycastResult>();
            es.RaycastAll(ped, results);
            if (results.Count == 0) return false;
            // 依次触发命中链上的 handler（从最上层往下，覆盖 Button / EventTriggerListener 等）
            bool any = false;
            foreach (var r in results)
            {
                var go = r.gameObject;
                if (hitPath == null) hitPath = HierPath(go.transform);
                var handled = ExecuteEvents.ExecuteHierarchy(go, ped, ExecuteEvents.pointerClickHandler);
                if (handled != null) any = true;
                // 补充：直接触发 EventTriggerListener（实现 IPointerClickHandler 但 ExecuteHierarchy 可能因多组件未命中）
                var etl = FindComponentByName(go, "EventTriggerListener");
                if (etl != null)
                {
                    var m = etl.GetType().GetMethod("OnPointerClick", BindingFlags.Public | BindingFlags.Instance);
                    if (m != null) { m.Invoke(etl, new object[] { ped }); any = true; }
                }
            }
            return any;
        }

        // 按类名查找组件（避免 GetComponent(string) 重载在不同 Unity 版本下的解析问题）
        static Component FindComponentByName(GameObject go, string typeName)
        {
            foreach (var c in go.GetComponents<Component>())
            {
                if (c != null && c.GetType().Name == typeName) return c;
            }
            return null;
        }

        // 直接点击：优先找目标上的 EventTriggerListener/Button 并触发，绕过坐标换算
        static string DirectClick(GameObject go)
        {
            // 沿层级向上找 EventTriggerListener
            Component etl = null;
            var cur = go;
            while (cur != null)
            {
                etl = FindComponentByName(cur, "EventTriggerListener");
                if (etl != null) break;
                cur = cur.transform.parent != null ? cur.transform.parent.gameObject : null;
            }
            if (etl != null)
            {
                var es = EventSystem.current;
                if (es == null)
                {
                    var goEs = new GameObject("_AiBridgeEventSystem");
                    es = goEs.AddComponent<EventSystem>();
                    goEs.AddComponent<StandaloneInputModule>();
                }
                var ped = new PointerEventData(es);
                ped.position = Vector2.zero;
                ped.button = PointerEventData.InputButton.Left;
                var m = etl.GetType().GetMethod("OnPointerClick", BindingFlags.Public | BindingFlags.Instance);
                if (m != null) m.Invoke(etl, new object[] { ped });
                return HierPath(etl.gameObject.transform);
            }
            var btn = go.GetComponent<Button>() ?? go.GetComponentInParent<Button>();
            if (btn != null)
            {
                if (btn.interactable) btn.onClick.Invoke();
                return HierPath(btn.gameObject.transform);
            }
            return null;
        }

        static string Click(string path, string text, float x, float y)
        {
            if (!float.IsNaN(x) && !float.IsNaN(y))
            {
                string hit;
                bool ok = PointClick(new Vector2(x, y), out hit);
                return Ok().B("clicked", ok).S("hit", hit).S("at", x + "," + y).End();
            }
            GameObject go = null;
            if (!string.IsNullOrEmpty(path)) go = FindOne(path);
            else if (!string.IsNullOrEmpty(text))
            {
                // 精确匹配优先，其次包含
                foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
                {
                    if (t == null || EditorUtility.IsPersistent(t) || !t.gameObject.activeInHierarchy) continue;
                    var l = LabelOf(t.gameObject);
                    if (l != null && l.Trim() == text.Trim()) { go = t.gameObject; break; }
                }
                if (go == null)
                {
                    foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
                    {
                        if (t == null || EditorUtility.IsPersistent(t) || !t.gameObject.activeInHierarchy) continue;
                        var l = LabelOf(t.gameObject);
                        if (l != null && l.Contains(text)) { go = t.gameObject; break; }
                    }
                }
            }
            if (go == null) return Err("target not found: " + (path ?? text));
            var rt = go.transform as RectTransform;
            Vector2 sp = Vector2.zero;
            if (rt != null)
            {
                var corners = new Vector3[4];
                rt.GetWorldCorners(corners);
                sp = RectTransformUtility.WorldToScreenPoint(null, (corners[0] + corners[2]) / 2f);
            }
            string hit2 = null;
            bool ok2 = false;
            if (rt != null) ok2 = PointClick(sp, out hit2);
            if (!ok2)
            {
                // 坐标换算失败时，直接触发目标上的 EventTriggerListener/Button
                hit2 = DirectClick(go);
                ok2 = hit2 != null;
            }
            return Ok().B("clicked", ok2).S("target", HierPath(go.transform)).S("hit", hit2).S("at", sp.x + "," + sp.y).End();
        }

        static string SetInput(string path, int index, string value)
        {
            var fields = new List<InputField>();
            var tmpFields = new List<Component>();
            var tmpType = Type.GetType("TMPro.TMP_InputField, Unity.TextMeshPro");
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (t == null || EditorUtility.IsPersistent(t) || !t.gameObject.activeInHierarchy) continue;
                var f = t.GetComponent<InputField>();
                if (f != null) { fields.Add(f); continue; }
                if (tmpType != null)
                {
                    var tf = t.GetComponent(tmpType);
                    if (tf != null) tmpFields.Add(tf);
                }
            }
            if (!string.IsNullOrEmpty(path))
            {
                var go = FindOne(path);
                if (go == null) return Err("not found: " + path);
                var f = go.GetComponent<InputField>();
                if (f != null)
                {
                    // 直接设 text（setter 内部会触发 onValueChanged），不手动重复触发，避免 InputField_WebGL 等回调清空
                    f.text = value;
                    return Ok().S("set", HierPath(go.transform)).S("value", value).End();
                }
                if (tmpType != null)
                {
                    var tf = go.GetComponent(tmpType);
                    if (tf != null) { tmpType.GetProperty("text").SetValue(tf, value, null); return Ok().S("set", HierPath(go.transform)).S("value", value).End(); }
                }
                return Err("no input field at " + path);
            }
            if (index < 0 || index >= fields.Count) return Err("input index out of range, count=" + fields.Count);
            var fi = fields[index];
            // 直接设 text，不手动重复触发回调
            fi.text = value;
            return Ok().S("set", HierPath(fi.transform)).S("index", index.ToString()).S("value", value).End();
        }

        // ---- 截图 ----
        static string Screenshot(string path, int size)
        {
            string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Temp/ai_shots");
            Directory.CreateDirectory(dir);
            string file = string.IsNullOrEmpty(path) ? Path.Combine(dir, "shot_" + DateTime.Now.ToString("HHmmss_fff") + ".png") : path;
            if (!EditorApplication.isPlaying)
            {
                // 非播放模式：渲染主相机（不含 Overlay UI）
                var cam = Camera.main;
                if (cam == null) return Err("no main camera in edit mode; enter play mode for game view capture");
                int w = size > 0 ? size * 16 / 9 : 1920, h = size > 0 ? size : 1080;
                var rt = new RenderTexture(w, h, 24);
                var prev = cam.targetTexture;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                File.WriteAllBytes(file, tex.EncodeToPNG());
                cam.targetTexture = prev;
                RenderTexture.active = null;
                UnityEngine.Object.DestroyImmediate(tex);
                rt.Release();
                return Ok().S("file", file).S("mode", "camera").End();
            }
            ScreenCapture.CaptureScreenshot(file, size > 1 ? size : 1);
            return Ok().S("file", file).S("mode", "gameview").S("note", "async, wait ~0.5s").End();
        }

        static string Console(int count, string type, bool clear)
        {
            var logs = AiBridgeServer.Snapshot(count, type);
            var arr = new List<string>();
            foreach (var l in logs)
                arr.Add(J.Obj("time", J.Q(l.time), "type", J.Q(l.type), "message", J.Q(l.message), "stack", J.Q(l.stack ?? "")));
            if (clear) AiBridgeServer.ClearLogs();
            var b = Ok();
            b.I("count", arr.Count);
            b.Raw("logs", "[" + string.Join(",", arr.ToArray()) + "]");
            return b.End();
        }

        // ---- 文件 ----
        static string Assets(string pattern, int max)
        {
            string root = Application.dataPath;
            var files = new List<string>();
            try
            {
                foreach (var f in Directory.GetFiles(root, string.IsNullOrEmpty(pattern) ? "*" : pattern, SearchOption.AllDirectories))
                {
                    if (f.EndsWith(".meta")) continue;
                    files.Add(f.Replace('\\', '/').Replace(root, "Assets"));
                    if (files.Count >= max) break;
                }
            }
            catch (Exception e) { return Err(e.Message); }
            var b = Ok();
            b.I("count", files.Count);
            b.Raw("files", "[" + string.Join(",", files.ConvertAll(J.Q).ToArray()) + "]");
            return b.End();
        }

        static string ReadFile(string path, int maxBytes)
        {
            try
            {
                if (!Path.IsPathRooted(path)) path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, path);
                if (!File.Exists(path)) return Err("no file: " + path);
                var text = File.ReadAllText(path);
                bool trunc = text.Length > maxBytes;
                if (trunc) text = text.Substring(0, maxBytes);
                return Ok().S("path", path).B("truncated", trunc).S("content", text).End();
            }
            catch (Exception e) { return Err(e.Message); }
        }

        static string WriteFile(string path, string content)
        {
            try
            {
                if (!Path.IsPathRooted(path)) path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, path);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, content, new UTF8Encoding(false));
                AssetDatabase.Refresh();
                return Ok().S("path", path).I("bytes", content.Length.ToString()).End();
            }
            catch (Exception e) { return Err(e.Message); }
        }

        static string Select(string path)
        {
            var go = FindOne(path);
            if (go == null) return Err("not found: " + path);
            Selection.activeGameObject = go;
            if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
            return Ok().S("selected", HierPath(go.transform)).End();
        }

        // ---- 返回值构造小工具 ----
        public static JB Ok() { return new JB().B("ok", true); }
        public static string Err(string msg) { return "{\"ok\":false,\"error\":" + J.Q(msg) + "}"; }
    }

    public class JB
    {
        readonly List<string> _parts = new List<string>();
        public JB B(string k, bool v) { _parts.Add(J.Q(k) + ":" + (v ? "true" : "false")); return this; }
        public JB I(string k, int v) { _parts.Add(J.Q(k) + ":" + v.ToString(CultureInfo.InvariantCulture)); return this; }
        public JB I(string k, string v) { _parts.Add(J.Q(k) + ":" + v); return this; }
        public JB F(string k, float v) { _parts.Add(J.Q(k) + ":" + v.ToString("0.###", CultureInfo.InvariantCulture)); return this; }
        public JB S(string k, string v) { _parts.Add(J.Q(k) + ":" + (v == null ? "null" : J.Q(v))); return this; }
        public JB Raw(string k, string json) { _parts.Add(J.Q(k) + ":" + (json ?? "null")); return this; }
        public string End() { return "{" + string.Join(",", _parts.ToArray()) + "}"; }
    }

    // ---------------- 极简 JSON ----------------
    public static class J
    {
        public static string Esc(string s)
        {
            if (s == null) return "";
            var sb = new StringBuilder(s.Length + 8);
            foreach (var ch in s)
            {
                switch (ch)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (ch < 32) sb.Append("\\u").Append(((int)ch).ToString("x4"));
                        else sb.Append(ch);
                        break;
                }
            }
            return sb.ToString();
        }
        public static string Q(string s) { return s == null ? "null" : "\"" + Esc(s) + "\""; }
        public static string N(float f) { return f.ToString("0.##", CultureInfo.InvariantCulture); }

        public static string Obj(params string[] kv)
        {
            var sb = new StringBuilder("{");
            for (int i = 0; i + 1 < kv.Length; i += 2)
            {
                if (i > 0) sb.Append(",");
                sb.Append('"').Append(Esc(kv[i])).Append("\":").Append(kv[i + 1]);
            }
            return sb.Append("}").ToString();
        }

        public class JB2 { }

        // --- 解析 ---
        public static Dictionary<string, object> ParseObject(string s)
        {
            int i = 0;
            var v = ParseValue(s, ref i);
            var d = v as Dictionary<string, object>;
            if (d == null) throw new Exception("root is not object");
            return d;
        }

        static object ParseValue(string s, ref int i)
        {
            SkipWs(s, ref i);
            if (i >= s.Length) throw new Exception("eof");
            char c = s[i];
            if (c == '{') return ParseObj(s, ref i);
            if (c == '[') return ParseArr(s, ref i);
            if (c == '"') return ParseStr(s, ref i);
            if (c == 't') { i += 4; return true; }
            if (c == 'f') { i += 5; return false; }
            if (c == 'n') { i += 4; return null; }
            int start = i;
            while (i < s.Length && "-+.eE0123456789".IndexOf(s[i]) >= 0) i++;
            return double.Parse(s.Substring(start, i - start), CultureInfo.InvariantCulture);
        }

        static Dictionary<string, object> ParseObj(string s, ref int i)
        {
            var d = new Dictionary<string, object>();
            i++; // {
            SkipWs(s, ref i);
            if (i < s.Length && s[i] == '}') { i++; return d; }
            while (i < s.Length)
            {
                SkipWs(s, ref i);
                string k = ParseStr(s, ref i);
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ':') i++;
                d[k] = ParseValue(s, ref i);
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ',') { i++; continue; }
                if (i < s.Length && s[i] == '}') { i++; break; }
                break;
            }
            return d;
        }

        static List<object> ParseArr(string s, ref int i)
        {
            var a = new List<object>();
            i++; // [
            SkipWs(s, ref i);
            if (i < s.Length && s[i] == ']') { i++; return a; }
            while (i < s.Length)
            {
                a.Add(ParseValue(s, ref i));
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ',') { i++; continue; }
                if (i < s.Length && s[i] == ']') { i++; break; }
                break;
            }
            return a;
        }

        static string ParseStr(string s, ref int i)
        {
            if (s[i] != '"') throw new Exception("expected string at " + i);
            i++;
            var sb = new StringBuilder();
            while (i < s.Length && s[i] != '"')
            {
                if (s[i] == '\\' && i + 1 < s.Length)
                {
                    i++;
                    switch (s[i])
                    {
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'u':
                            sb.Append((char)System.Convert.ToInt32(s.Substring(i + 1, 4), 16));
                            i += 4;
                            break;
                        default: sb.Append(s[i]); break;
                    }
                }
                else sb.Append(s[i]);
                i++;
            }
            i++; // closing quote
            return sb.ToString();
        }

        static void SkipWs(string s, ref int i)
        {
            while (i < s.Length && (s[i] == ' ' || s[i] == '\n' || s[i] == '\r' || s[i] == '\t')) i++;
        }

        public static string Str(Dictionary<string, object> d, string k, string def)
        {
            object v;
            if (d != null && d.TryGetValue(k, out v) && v != null) return v.ToString();
            return def;
        }
        public static int Int(Dictionary<string, object> d, string k, int def)
        {
            object v;
            if (d != null && d.TryGetValue(k, out v) && v != null)
            {
                double dd;
                if (v is double) return (int)(double)v;
                if (int.TryParse(v.ToString(), out int ii)) return ii;
                if (double.TryParse(v.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out dd)) return (int)dd;
            }
            return def;
        }
        public static float Float(Dictionary<string, object> d, string k, float def)
        {
            object v;
            if (d != null && d.TryGetValue(k, out v) && v != null)
            {
                if (v is double) return (float)(double)v;
                float f;
                if (float.TryParse(v.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out f)) return f;
            }
            return def;
        }
        public static bool Bool(Dictionary<string, object> d, string k, bool def)
        {
            object v;
            if (d != null && d.TryGetValue(k, out v) && v != null)
            {
                if (v is bool) return (bool)v;
                return v.ToString() == "1" || v.ToString().ToLower() == "true";
            }
            return def;
        }
        public static List<object> Args(Dictionary<string, object> d, string k)
        {
            object v;
            if (d != null && d.TryGetValue(k, out v)) return v as List<object>;
            return null;
        }
    }
}
#endif
