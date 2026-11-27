using System.Linq;
using UnityEditor;
using UnityEngine;

namespace KW.EditorTools
{
    /// <summary>Prints the imported bounds of the view models (axis check). Batch: -executeMethod KW.EditorTools.ModelInspector.Run</summary>
    public static class ModelInspector
    {
        public static void Run()
        {
            foreach (var name in new[] { "Arm", "Shovel_3", "Bucket_0", "BucketFill" })
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Models/ViewModel/{name}.fbx");
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                {
                    var t = mf.transform;
                    var v = mf.sharedMesh.vertices.Select(p => go.transform.InverseTransformPoint(t.TransformPoint(p))).ToArray();
                    var mn = v.Aggregate(Vector3.Min);
                    var mx = v.Aggregate(Vector3.Max);
                    // the vertex farthest from the origin tells where the tool points
                    var far = v.OrderByDescending(p => p.sqrMagnitude).First();
                    Debug.Log($"[KW Inspect] {name}/{mf.name}: min {mn:F2} max {mx:F2} far {far:F2} localRot {t.localEulerAngles:F0} localScale {t.localScale:F2}");
                }
            }
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
    }
}
