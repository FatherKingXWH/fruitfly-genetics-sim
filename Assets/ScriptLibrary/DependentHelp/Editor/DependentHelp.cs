
/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：CSharpMyScript.cs
* 文件版本：1.0
* 创建时间：2022/10/13 11:43:51
* 作者名称：WangGuannan
* 文件描述：

*****************************************************/

using Mono.Cecil;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;

namespace WisdomTree.Common.Function
{
    public class DependentHelp
    {
        public static int GetDependencyCount(MethodInfo methodInfo)
        {
            return BuildDependency(methodInfo).Count;
        }

        public static void LogDependency(MethodInfo methodInfo, System.Action<string> logAction)
        {
            List<List<MethodReference>> r = BuildDependency(methodInfo);
            for (int i = 0; i < r.Count; i++)
            {
                string s = "";
                for (int j = 0; j < r[i].Count; j++)
                {
                    s += r[i][j];

                    if (j != r[i].Count - 1)
                    {
                        s += "\n";
                    }
                }
                logAction.Invoke(s);
            }
        }

        public static List<List<MethodReference>> BuildDependency(MethodInfo methodInfo)
        {
            if (methodInfo == null)
            {
                return new List<List<MethodReference>>();
            }

            var info = GetMethod(methodInfo);
            var types = info.assembly.Modules.SelectMany(m => m.GetTypes()).ToArray();
            var r = new List<List<MethodReference>>();

            DrillDownDependency(types, info.methodDefinition, new List<MethodReference>() { info.methodDefinition }, r);

            return r;
        }

        private static void DrillDownDependency(TypeDefinition[] allTypes, MethodReference method, List<MethodReference> foreHead, List<List<MethodReference>> result)
        {
            foreach (var type in allTypes)
            {
                foreach (var m in type.Methods)
                {
                    if (m.HasBody &&
                        m.Body.Instructions.Any(il =>
                        {
                            if (il.OpCode == Mono.Cecil.Cil.OpCodes.Call)
                            {
                                var mRef = il.Operand as MethodReference;
                                if (mRef != null && string.Equals(mRef.FullName, method.FullName, System.StringComparison.InvariantCultureIgnoreCase))
                                {
                                    return true;
                                }
                            }
                            return false;
                        }))
                    {
                        List<MethodReference> r = new List<MethodReference>(foreHead);
                        r.Insert(0, m);
                        result.Add(r);
                        DrillDownDependency(allTypes, m, r, result);
                    }
                }
            }
        }

        private static (AssemblyDefinition assembly, MethodDefinition methodDefinition) GetMethod(MethodInfo method)
        {
            AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(method.DeclaringType.Assembly.Location);
            TypeDefinition typeDefinition = assembly.MainModule.Types.FirstOrDefault(t => t.Name == method.DeclaringType.Name);
            MethodDefinition methodDefinition = typeDefinition.Methods.FirstOrDefault(t => MethodEqual(t, method));
            return (assembly, methodDefinition);
        }

        private static bool MethodEqual(MethodDefinition methodDefinition, MethodInfo methodInfo)
        {
            return methodInfo.DeclaringType.Name == methodDefinition.DeclaringType.Name && methodInfo.Name == methodDefinition.Name && methodInfo.GetParameters().Length == methodDefinition.Parameters.Count && methodInfo.ReturnType.Name == methodDefinition.ReturnType.Name;
        }

    }
}