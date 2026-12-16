

/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：CommandLog.cs
* 文件版本：1.0
* 创建时间：2022/08/30 01:42:26
* 作者名称：WangGuannan
* 文件描述：

*****************************************************/

using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

[assembly: UnityEngine.Scripting.Preserve]
namespace WisdomTree.Common.Function
{
    public class ParamInfoAttribute : Attribute
    {
        public int length = 0;
        public string description = "";

        public ParamInfoAttribute(int length = 0, string description = null)
        {
            this.length = length;
            this.description = description;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    public static class CommandLog
    {
        private static Dictionary<string, object> tempDic = new Dictionary<string, object>();
        private static bool showLog = false;

        private static void UpdateDic(string key, object value)
        {
            if (tempDic.ContainsKey(key))
            {
                tempDic[key] = value;
                Log(LogType.info, $"{key}<={value}");
            }
            else
            {
                tempDic.Add(key, value);
                Log(LogType.info, $"{key}<+{value}");
            }
        }

        private enum LogType
        {
            command,
            info,
            error,
            common,
        }

        private static void Log(LogType logType, string info)
        {
            if (!showLog && (logType == LogType.info || logType == LogType.command)) return;

            switch (logType)
            {
                case LogType.command:
                case LogType.info:
                case LogType.error:
                    Debug.Log($"{logType.ToString().ToUpper()}: {info}");
                    return;
                case LogType.common:
                    Debug.Log(info);
                    return;
            }
        }

        public static void Command(string command, string[] param)
        {
            Log(LogType.command, command);
            MethodInfo methodInfo = typeof(CommandLog).GetMethod("Command_" + command, BindingFlags.Public | BindingFlags.Static | BindingFlags.IgnoreCase);
            if (methodInfo == null)
            {
                Log(LogType.error, $"command({command}) not exist.");
                return;
            }

            ParamInfoAttribute paramLength = methodInfo.GetCustomAttribute<ParamInfoAttribute>();
            int pl = paramLength == null ? 0 : paramLength.length;
            if (param.Length == pl || pl < 0)
            {
                methodInfo.Invoke(null, new object[] { param });
            }
            else
            {
                StringBuilder builder = new StringBuilder();
                builder.AppendLine($"paramLength need to {pl}.");
                for (int i = 0; i < param.Length; i++)
                {
                    builder.AppendLine(param[i]);
                }
                Log(LogType.error, builder.ToString());
            }

        }

        public static void Command_Help(string[] param)
        {
            MethodInfo[] methodInfos = typeof(CommandLog).GetMethods(BindingFlags.Static | BindingFlags.Public);
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < methodInfos.Length; i++)
            {
                if (methodInfos[i].Name.StartsWith("Command_"))
                {
                    string[] ss = methodInfos[i].Name.Split('_');
                    if (ss.Length == 2)
                    {
                        ParamInfoAttribute paramInfo = methodInfos[i].GetCustomAttribute<ParamInfoAttribute>();
                        if (paramInfo != null)
                        {
                            builder.AppendLine($"-{ss[1].ToLower()}({Mathf.Abs(paramInfo.length)}{(paramInfo.length < 0 ? "+" : "")}), {paramInfo.description}");
                        }
                        else
                        {
                            builder.AppendLine($"-{ss[1].ToLower()}");
                        }
                    }
                }
            }
            Log(LogType.common, builder.ToString());
        }

        [ParamInfo(1, "设置内部log开启状态")]
        public static void Command_Log(string[] param)
        {
            if (bool.TryParse(param[0], out bool open))
            {
                showLog = open;
                Log(LogType.common, $"Set showlog {showLog}.");
            }
        }

        public static void Command_DicClear(string[] param)
        {
            tempDic.Clear();
            Log(LogType.info, $"Dic Clear");
        }

        public static void Command_DicShow(string[] param)
        {
            StringBuilder builder = new StringBuilder();
            foreach (var item in tempDic)
            {
                builder.AppendLine($"{item.Key}:    {item.Value}");
            }
            Log(LogType.common, builder.ToString());
        }

        [ParamInfo(3, "创建对象")]
        public static void Command_Create(string[] param)
        {
            Type type = GetTypeFromStr(param[0]);
            object r = GetObjectByString(param[1], type);
            Log(LogType.info, $"{r}");
            if (param[2] != "_")
            {
                UpdateDic(param[2], r);
            }
        }

        [ParamInfo(2, "从Resources中加载并创建物体")]
        public static void Command_Instantiate(string[] param)
        {
            UnityEngine.Object r = UnityEngine.Object.Instantiate(Resources.Load(param[0]));
            Log(LogType.info, $"{r}");
            if (param[1] != "_")
            {
                UpdateDic(param[1], r);
            }
        }

        [ParamInfo(2, "创建GameObject")]
        public static void Command_NewGameObject(string[] param)
        {
            GameObject r = new GameObject(param[0]);
            Log(LogType.info, $"{r}");
            if (param[1] != "_")
            {
                UpdateDic(param[1], r);
            }
        }

        public static void Command_ShowList(string[] param)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("GameObjectList:");
            GameObject[] gos = GetAllGameObjects(SceneManager.GetActiveScene());
            for (int i = 0; i < gos.Length; i++)
            {
                builder.AppendLine($"{i} {GeTransformName(gos[i].transform)}");
            }
            Log(LogType.common, builder.ToString());
        }

        [ParamInfo(1, "显示对象类型的成员对象")]
        public static void Command_ShowTypeMember(string[] param)
        {
            if (!tempDic.TryGetValue(param[0], out object target)) return;

            StringBuilder builder = new StringBuilder();
            builder.AppendLine($"{target.GetType()}:{target}");

            Type type = target.GetType();

            MemberInfo[] members = type.GetMembers(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            for (int i = 0; i < members.Length; i++)
            {
                switch (members[i].MemberType)
                {
                    case MemberTypes.All:
                        break;
                    case MemberTypes.Constructor:
                        break;
                    case MemberTypes.Custom:
                        break;
                    case MemberTypes.Event:
                        break;
                    case MemberTypes.Field:
                        FieldInfo fieldInfo = members[i] as FieldInfo;
                        builder.AppendLine($"   {nameof(FieldInfo)}:    {fieldInfo.Name}:{fieldInfo.FieldType}");
                        break;
                    case MemberTypes.Method:
                        MethodInfo methodInfo = members[i] as MethodInfo;
                        builder.AppendLine($"   {nameof(MethodInfo)}:    {methodInfo.Name}:{methodInfo.ReturnType}");
                        ParameterInfo[] parameters = methodInfo.GetParameters();
                        for (int j = 0; j < parameters.Length; j++)
                        {
                            builder.AppendLine($"    {nameof(ParameterInfo)}:    {parameters[j].Name}:{parameters[j].ParameterType}");
                        }
                        break;
                    case MemberTypes.NestedType:
                        break;
                    case MemberTypes.Property:
                        PropertyInfo propertyInfo = members[i] as PropertyInfo;
                        builder.AppendLine($"   {nameof(PropertyInfo)}:    {propertyInfo.Name}:{propertyInfo.PropertyType}{(propertyInfo.CanRead ? "(get)" : "")}{(propertyInfo.CanWrite ? "(set)" : "")}");
                        break;
                    case MemberTypes.TypeInfo:
                        break;
                    default:
                        break;
                }
            }

            Log(LogType.common, builder.ToString());
        }

        [ParamInfo(1, "显示对象类型的成员对象")]
        public static void Command_ShowMember(string[] param)
        {
            if (!tempDic.TryGetValue(param[0], out object target)) return;

            StringBuilder builder = new StringBuilder();
            builder.AppendLine($"{target.GetType()}:{target}");

            Type type = target.GetType();

            MemberInfo[] members = type.GetMembers(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            for (int i = 0; i < members.Length; i++)
            {
                if (members[i].GetCustomAttribute<ObsoleteAttribute>() != null) continue;

                switch (members[i].MemberType)
                {
                    case MemberTypes.All:
                        break;
                    case MemberTypes.Constructor:
                        break;
                    case MemberTypes.Custom:
                        break;
                    case MemberTypes.Event:
                        break;
                    case MemberTypes.Field:
                        FieldInfo fieldInfo = members[i] as FieldInfo;
                        builder.AppendLine($"   {fieldInfo.Name}:{ObjectToString(fieldInfo.GetValue(target))}");
                        break;
                    case MemberTypes.Method:
                        break;
                    case MemberTypes.NestedType:
                        break;
                    case MemberTypes.Property:
                        PropertyInfo propertyInfo = members[i] as PropertyInfo;
                        builder.AppendLine($"   {propertyInfo.Name}:{(propertyInfo.CanRead ? ObjectToString(propertyInfo.GetValue(target)) : "_")}");
                        break;
                    case MemberTypes.TypeInfo:
                        break;
                    default:
                        break;
                }
            }

            Log(LogType.common, builder.ToString());
        }

        [ParamInfo(3)]
        public static void Command_GetProperty(string[] param)
        {
            if (!tempDic.TryGetValue(param[0], out object target)) return;

            string property = param[1];
            Type type = target.GetType();
            PropertyInfo propertyInfo = type.GetProperty(property, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (propertyInfo == null)
            {
                Log(LogType.error, $"property({property}) not exist.");
                return;
            }

            object r = propertyInfo.GetValue(target);
            Log(LogType.info, $"{r}");
            if (param[2] != "_")
            {
                UpdateDic(param[2], r);
            }
        }

        [ParamInfo(3)]
        public static void Command_SetProperty(string[] param)
        {
            if (!tempDic.TryGetValue(param[0], out object target)) return;

            string property = param[1];
            string value = param[2];
            Type type = target.GetType();
            PropertyInfo propertyInfo = type.GetProperty(property, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (propertyInfo == null)
            {
                Log(LogType.error, $"property({property}) not exist.");
                return;
            }

            object r = GetObjectByString(value, propertyInfo.PropertyType);
            if (r != null)
            {
                propertyInfo.SetValue(target, r);
                Log(LogType.info, $"{param[0]}.{property}=>{r}");
            }
        }

        [ParamInfo(3)]
        public static void Command_GetField(string[] param)
        {
            if (!tempDic.TryGetValue(param[0], out object target)) return;

            string field = param[1];
            Type type = target.GetType();
            FieldInfo fieldInfo = type.GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (fieldInfo == null)
            {
                Log(LogType.error, $"field({field}) not exist.");
                return;
            }

            object r = fieldInfo.GetValue(target);
            Log(LogType.info, $"{r}");
            if (param[2] != "_")
            {
                UpdateDic(param[2], r);
            }
        }

        [ParamInfo(3)]
        public static void Command_SetField(string[] param)
        {
            if (!tempDic.TryGetValue(param[0], out object target)) return;

            string field = param[1];
            string value = param[2];

            Type type = target.GetType();
            FieldInfo fieldInfo = type.GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (fieldInfo == null)
            {
                Log(LogType.error, $"field({field}) not exist.");
                return;
            }

            object r = GetObjectByString(value, fieldInfo.FieldType);
            if (r != null)
            {
                fieldInfo.SetValue(target, r);
                Log(LogType.info, $"{param[0]}.{field}=>{r}");
            }
        }

        [ParamInfo(-3)]
        public static void Command_Method(string[] param)
        {
            if (param.Length < 3)
            {
                Log(LogType.error, $"paramLength need to {3}+.");
                return;
            }

            if (!tempDic.TryGetValue(param[0], out object target)) return;

            string method = param[1];
            Type type = target.GetType();
            MethodInfo methodInfo = type.GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            ParameterInfo[] parameterInfos = methodInfo.GetParameters();
            if (param.Length - 3 != parameterInfos.Length)
            {
                Log(LogType.error, $"paramLength need to {parameterInfos.Length}.");
                return;
            }

            List<object> ps = new List<object>();
            for (int i = 3; i < param.Length; i++)
            {
                ps.Add(GetObjectByString(param[i], parameterInfos[i - 3].ParameterType));
            }

            Log(LogType.info, "Method Complete");
            object r = methodInfo.Invoke(target, ps.ToArray());
            if (param[2] != "_")
            {
                Log(LogType.info, $"{r}");
                UpdateDic(param[2], r);
            }
        }

        [ParamInfo(3)]
        public static void Command_GetStaticProperty(string[] param)
        {
            if (!tempDic.TryGetValue(param[0], out object target)) return;

            string property = param[1];
            Type type = (Type)target;
            PropertyInfo propertyInfo = type.GetProperty(property, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (propertyInfo == null)
            {
                Log(LogType.error, $"property({property}) not exist.");
                return;
            }

            object r = propertyInfo.GetValue(null);
            Log(LogType.info, $"{r}");
            if (param[2] != "_")
            {
                UpdateDic(param[2], r);
            }
        }

        [ParamInfo(3)]
        public static void Command_SetStaticProperty(string[] param)
        {
            if (!tempDic.TryGetValue(param[0], out object target)) return;

            string property = param[1];
            string value = param[2];
            Type type = (Type)target;
            PropertyInfo propertyInfo = type.GetProperty(property, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (propertyInfo == null)
            {
                Log(LogType.error, $"property({property}) not exist.");
                return;
            }

            object r = GetObjectByString(value, propertyInfo.PropertyType);
            if (r != null)
            {
                propertyInfo.SetValue(null, r);
                Log(LogType.info, $"{param[0]}.{property}=>{r}");
            }
        }

        [ParamInfo(3)]
        public static void Command_GetStaticField(string[] param)
        {
            if (!tempDic.TryGetValue(param[0], out object target)) return;

            string field = param[1];
            Type type = (Type)target;
            FieldInfo fieldInfo = type.GetField(field, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (fieldInfo == null)
            {
                Log(LogType.error, $"field({field}) not exist.");
                return;
            }

            object r = fieldInfo.GetValue(target);
            Log(LogType.info, $"{r}");
            if (param[2] != "_")
            {
                UpdateDic(param[2], r);
            }
        }

        [ParamInfo(3)]
        public static void Command_SetStaticField(string[] param)
        {
            if (!tempDic.TryGetValue(param[0], out object target)) return;

            string field = param[1];
            string value = param[2];

            Type type = (Type)target;
            FieldInfo fieldInfo = type.GetField(field, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (fieldInfo == null)
            {
                Log(LogType.error, $"field({field}) not exist.");
                return;
            }

            object r = GetObjectByString(value, fieldInfo.FieldType);
            if (r != null)
            {
                fieldInfo.SetValue(null, r);
                Log(LogType.info, $"{param[0]}.{field}=>{r}");
            }
        }

        [ParamInfo(-1)]
        public static void Command_StaticMethod(string[] param)
        {
            if (param.Length < 3)
            {
                Log(LogType.error, $"paramLength need to {3}+.");
                return;
            }

            if (!tempDic.TryGetValue(param[0], out object target)) return;

            string method = param[1];
            Type type = (Type)target;
            MethodInfo methodInfo = type.GetMethod(method, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            ParameterInfo[] parameterInfos = methodInfo.GetParameters();
            if (param.Length + 3 != parameterInfos.Length)
            {
                Log(LogType.error, $"paramLength need to {parameterInfos.Length}.");
                return;
            }

            List<object> ps = new List<object>();
            for (int i = 3; i < param.Length; i++)
            {
                ps.Add(GetObjectByString(param[i], parameterInfos[i - 3].ParameterType));
            }

            Log(LogType.info, "Method Complete");
            object r = methodInfo.Invoke(null, ps.ToArray());
            if (param[2] != "_")
            {
                Log(LogType.info, $"{r}");
                UpdateDic(param[2], r);
            }
        }


        private static Dictionary<string, string> operateFuncDic = new Dictionary<string, string>()
        {
            { "+", "op_Addition" },
            { "-", "op_Subtraction" },
            { "*", "op_Multiply" },
            { "/", "op_Division" },
            { "==", "op_Equality" },
            { "!=", "op_Inequality" },
        };
        [ParamInfo(4, "简单运算符计算")]
        public static void Command_Operate(string[] param)
        {
            if (!tempDic.TryGetValue(param[1], out object v1)) return;
            if (!tempDic.TryGetValue(param[2], out object v2)) return;
            string op = param[0];

            if (!operateFuncDic.ContainsKey(op))
            {
                Log(LogType.error, $"{v1} has not {op} method.");
                return;
            }

            MethodInfo opMethod = v1.GetType().GetMethod(operateFuncDic[op.ToString()], BindingFlags.Static | BindingFlags.Public);
            if (opMethod == null)
            {
                Log(LogType.error, $"{v1} has not {op} method.");
                return;
            }

            object r = opMethod.Invoke(null, new object[] { v1, v2 });
            Log(LogType.info, $"{r}");
            if (param[3] != "_")
            {
                UpdateDic(param[3], r);
            }

            /*
            if (!tempDic.TryGetValue(param[1].Substring(1), out object v1)) return;
            if (!tempDic.TryGetValue(param[2].Substring(1), out object v2)) return;
            string op = param[0];

            dynamic d1 = v1;
            dynamic d2 = v2;
            object r;
            switch (op)
            {
                case "+":
                    r = d1 + d2;
                    break;
                case "-":
                    r = d1 - d2;
                    break;
                case "*":
                    r = d1 * d2;
                    break;
                case "/":
                    r = d1 / d2;
                    break;
                case "%":
                    r = d1 % d2;
                    break;
                case "==":
                    r = d1 == d2;
                    break;
                case "!=":
                    r = d1 != d2;
                    break;
                default:
                    Log(LogType.error, $"{op} is invalid.");
                    return;
                */
        }

        [ParamInfo(1)]
        public static void Command_Show(string[] param)
        {
            if (!tempDic.TryGetValue(param[0], out object target)) return;
            Log(LogType.common, target.ToString());
        }


        [ParamInfo(2, "根据物体名称获取GameObject")]
        public static void Command_GetByName(string[] param)
        {
            GameObject gameObject = GameObject.Find(param[0]);
            if (gameObject == null)
            {
                Log(LogType.info, $"{param[0]} not exist.");
            }

            if (param[1] != "_")
            {
                UpdateDic(param[1], gameObject);
            }
        }

        [ParamInfo(2, "根据层级列表中的id获取GameObject")]
        public static void Command_GetByID(string[] param)
        {
            int intId = int.Parse(param[0]);

            GameObject gameObject = GetAllGameObjects(SceneManager.GetActiveScene())[intId];

            if (gameObject == null)
            {
                Log(LogType.info, $"{intId} not exist.");
            }

            if (param[1] != "_")
            {
                UpdateDic(param[1], gameObject);
            }
        }

        [ParamInfo(2, "根据类型名称获取对象，类型名称请使用(程序集@命名空间类名称)，如UnityEngine@UnityEngine.GameObject")]
        public static void Command_GetByType(string[] param)
        {
            Type type = GetTypeFromStr(param[0]);
            if (type == null)
            {
                Log(LogType.error, $"type({param[0]}) not exist.");
                return;
            }

            UnityEngine.Object r = UnityEngine.Object.FindObjectOfType(type);
            Log(LogType.info, $"{r}");
            if (param[1] != "_")
            {
                UpdateDic(param[1], r);
            }
        }

        [ParamInfo(3, "获取Component")]
        public static void Command_GetCompoment(string[] param)
        {
            if (!tempDic.TryGetValue(param[0], out object target)) return;
            Type type = GetTypeFromStr(param[1]);
            if (type == null)
            {
                Log(LogType.error, $"type({param[1]}) not exist.");
                return;
            }
            if (!type.IsSubclassOf(typeof(Component)))
            {
                Log(LogType.error, $"type({param[1]}) is not compoment.");
                return;
            }

            Component r;
            if (target is GameObject)
            {
                r = (target as GameObject).GetComponentInChildren(type, true);
            }
            else if (target is Component)
            {
                r = (target as Component).GetComponentInChildren(type, true);
            }
            else
            {
                Log(LogType.error, $"type({param[1]}) is not gameObject or compoment.");
                return;
            }

            Log(LogType.info, $"{r}");
            if (param[2] != "_")
            {
                UpdateDic(param[2], r);
            }
        }

        [ParamInfo(2, "获取类型，使用(程序集@命名空间类名称)，如UnityEngine@UnityEngine.GameObject")]
        public static void Command_GetType(string[] param)
        {
            string typeName = param[0];

            Type type = GetTypeFromStr(typeName);
            if (type == null)
            {
                Log(LogType.error, $"type({typeName}) not exist.");
                return;
            }

            if (param[1] != "_")
            {
                UpdateDic(param[1], type);
            }
        }

        private static GameObject[] GetAllGameObjects(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();

            List<GameObject> gos = new List<GameObject>();
            for (int i = 0; i < roots.Length; i++)
            {
                gos.AddRange(Array.ConvertAll(roots[i].GetComponentsInChildren<Transform>(true), p => p.gameObject));
            }

            return gos.ToArray();
        }

        private static string GeTransformName(Transform transform)
        {
            StringBuilder builder = new StringBuilder();

            builder.Insert(0, transform.name);
            transform = transform.parent;
            while (transform != null)
            {
                builder.Insert(0, transform.name + "/");
                transform = transform.parent;
            }

            return builder.ToString();

        }

        private static object GetObjectByString(string str, Type type)
        {
            if (str.StartsWith("@"))
            {
                string s2 = str.Substring(1);
                if (tempDic.ContainsKey(s2) && tempDic[s2].GetType() == type)
                {
                    return tempDic[s2];
                }
            }

            if (type == typeof(string))
            {
                return str;
            }

            if (str.StartsWith("$"))
            {
                string[] s2 = str.Substring(1).Split(',');
                return Activator.CreateInstance(type, s2);
            }

            return JsonConvert.DeserializeObject(str, type);
        }

        private static Type GetTypeFromStr(string str)
        {
            string[] ss = str.Split('@');
            if (ss.Length == 1)
            {
                Dictionary<Assembly, string[]> commonDic = new Dictionary<Assembly, string[]>()
                {
                    { Assembly.Load("mscorlib"), new string[]{ "System.", "" } },
                    { Assembly.Load("UnityEngine"), new string[]{ "UnityEngine.", "" } },
                    { Assembly.Load("UnityEngine.UI"), new string[]{ "UnityEngine.UI.", "" } },
                };
                foreach (var item in commonDic)
                {
                    Type type;
                    for (int i = 0; i < item.Value.Length; i++)
                    {
                        type = item.Key.GetType(item.Value[i] + ss[0]);
                        if (type != null)
                        {
                            return type;
                        }
                    }
                }
                return null;
            }
            else if (ss.Length == 2)
            {
                Assembly assembly = Assembly.Load(ss[0]);
                if (assembly == null)
                {
                    return null;
                }

                Type type = assembly.GetType(ss[1]);
                return type;
            }

            return null;
        }

        private static string ObjectToString(object obj)
        {
            if (obj == null) return "null";
            Type type = obj.GetType();
            StringBuilder sb = new StringBuilder();
            if (type.IsArray)
            {
                Type t2 = type.GetElementType();
                Array array = (Array)obj;
                sb.AppendLine();
                for (int i = 0; i < array.Length; i++)
                {
                    sb.AppendLine($"Array{i}:{ObjectToString(array.GetValue(i))}");
                }
                return sb.ToString();
            }
            if (type == typeof(Material))
            {
                Material mat = (Material)obj;
                sb.AppendLine(mat.name);
                sb.AppendLine(ObjectToString(mat.shader));
                sb.AppendLine(mat.color.ToString());
                sb.AppendLine(mat.mainTexture.name);
                return sb.ToString();
            }
            if (type == typeof(Shader))
            {
                Shader shader = (Shader)obj;
                sb.Append(shader.name);
                return sb.ToString();
            }
            else
            {
                return obj.ToString();
            }
        }
    }
}