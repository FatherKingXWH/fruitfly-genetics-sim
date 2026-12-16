using UnityEngine;
using UObject = UnityEngine.Object;

namespace SK.Framework
{
    public static class GameObjectExtension
    {
        public static GameObject Activate(this GameObject self)
        {
            self.SetActive(true);
            return self;
        }
        public static GameObject Deactivate(this GameObject self)
        {
            self.SetActive(false);
            return self;
        }
        public static GameObject ActiveInvert(this GameObject self)
        {
            self.SetActive(!self.activeSelf);
            return self;
        }
        public static GameObject SetName(this GameObject self, string name)
        {
            self.name = name;
            return self;
        }
        public static GameObject SetLayer(this GameObject self, int layer)
        {
            self.layer = layer;
            return self;
        }
        public static GameObject SetLayer(this GameObject self, string layer)
        {
            self.layer = LayerMask.NameToLayer(layer);
            return self;
        }
        public static GameObject SetTag(this GameObject self, string tag)
        {
            self.tag = tag;
            return self;
        }
        public static GameObject RemoveComponent<T>(this GameObject self) where T : Component
        {
            T targetComponent = self.GetComponent<T>();
            if (null == targetComponent)
            {
                UObject.Destroy(targetComponent);
            }
            return self;
        }
        public static void Destroy(this GameObject self)
        {
            if (null != self)
            {
                UObject.Destroy(self);
            }
        }
        public static void Destroy(this GameObject self, float delay)
        {
            if (null != self)
            {
                UObject.Destroy(self, delay);
            }
        }

        /*public static T GetOrAddComponent<T>(this GameObject self) where T : Component
        {
            T retT = self.GetComponent<T>();
            return retT ? retT : self.AddComponent<T>();
        }*/

        public static T SetActive<T>(this T self, bool state) where T : Component
        {
            self.gameObject.SetActive(state);
            return self;
        }

        public static bool IsActiveSelf<T>(this T self) where T : Component
        {
            return self.gameObject.activeSelf;
        }

        public static void DestroyGameObject<T>(this T self) where T : Component
        {
            if (self && self.gameObject)
            {
                UObject.Destroy(self.gameObject);
            }
        }

        public static void DestroyGameObject<T>(this T self, float delay) where T : Component
        {
            if (self && self.gameObject)
            {
                UObject.Destroy(self.gameObject, delay);
            }
        }

        public static Mesh GetMeshFromMeshFilter(this GameObject self)
        {
            MeshFilter meshFilter = self.GetComponent<MeshFilter>();
            var sharedMesh = meshFilter.sharedMesh;
            return meshFilter && sharedMesh ? sharedMesh : null;
        }

        public static Mesh GetMeshFromSkinnedMeshRenderer(this GameObject self)
        {
            SkinnedMeshRenderer skinnedMeshRenderer = self.GetComponent<SkinnedMeshRenderer>();
            var sharedMesh = skinnedMeshRenderer.sharedMesh;
            return skinnedMeshRenderer && sharedMesh ? sharedMesh : null;
        }

        public static Material GetMaterial(this GameObject self)
        {
            MeshRenderer meshRenderer = self.GetComponent<MeshRenderer>();
            return meshRenderer ? meshRenderer.material : null;
        }

        public static bool IsVisible(this GameObject self, Camera camera)
        {
            Collider collider = self.GetComponent<Collider>();
            if (null == collider) return false;
            Plane[] planes = GeometryUtility.CalculateFrustumPlanes(camera);
            return GeometryUtility.TestPlanesAABB(planes, collider.bounds);
        }

        /// <summary>
        /// 实例化一个对象并将其添加到指定的父级。
        /// </summary>
        public static GameObject InstantiateAddParent(this GameObject prefab, GameObject parent)
        {
            GameObject go = UnityEngine.Object.Instantiate(prefab);
#if UNITY_EDITOR
            UnityEditor.Undo.RegisterCreatedObjectUndo(go, "Create Object");
#endif
            if (go != null && parent != null)
            {
                go.SetLayer(parent.layer);
                Transform t = go.transform;
                t.SetParent(parent.transform);
                t.localPosition = Vector3.zero;
                t.localRotation = Quaternion.identity;
                t.localScale = Vector3.one;
                go.layer = parent.layer;
                go.SetActive(true);
            }

            return go;
        }

        public static void SetChildObjState(this GameObject prefab, int index, bool state)
        {
            prefab.transform.GetChild(index).SetActive(state);
        }
    }
}