using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // HANGAR01: targeted bake of only the A2 shaft and new interior.
    public static class M05CarrierHangarAuthoring
    {
        internal const string PrefabPath = "Assets/_Project/Prefabs/Environment/DC11_A2_NavalCarrierRefined.prefab";
        private const string Art = "Assets/_Project/Art/Environment/DC11_Carriers/A2_Refined/";
        private const string Aircraft = "Assets/_Project/Prefabs/Aircraft/DC07_B_Harrier_";
        private static readonly string[] Parts = { "Lift_Well", "HangarInterior", "HangarCeiling" };

        [MenuItem("Air Combat/Authoring/Carrier/Prepare M05 A2 hangar (HANGAR01)")]
        public static void Install()
        {
            CheckEditMode();
            Require<GameObject>(PrefabPath);
            var fighter = Require<GameObject>(Aircraft + "Fighter.prefab");
            var bomber = Require<GameObject>(Aircraft + "Bomber.prefab");
            var source = DC11RefinedGeometry.BuildLiftForHangar();
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            var pending = new List<(MeshFilter filter, Mesh mesh)>();
            try
            {
                var ship = root.transform;
                var lift = ship.Find("GroupLift"); var lower = ship.Find("LiftLower");
                if (!lift || !lower || (lift.localPosition - new Vector3(0f,22f,0f)).sqrMagnitude > .0001f ||
                    (lower.localPosition - new Vector3(0f,14f,0f)).sqrMagnitude > .0001f)
                    throw new InvalidOperationException("HANGAR01: unexpected A2 lift layout.");
                for (int i = 0; i < 6; i++)
                {
                    var bay = lift.Find($"VTOL_{i+1:00}");
                    Vector3 expected = new Vector3((i%3-1)*15.7f,0f,i<3 ? -18f : 18f);
                    if (!bay || (bay.localPosition-expected).sqrMagnitude > .0001f)
                        throw new InvalidOperationException("HANGAR01: unexpected A2 parking socket.");
                }
                if (!ship.Find("Lift_Well")) throw new InvalidOperationException("HANGAR01: missing A2 shaft.");
                Require<Mesh>(Art + "Lift_Well.asset");
                foreach (string name in Parts)
                {
                    var part = source.Parts.Single(p => p.Name == name);
                    var child = Child(ship,name);
                    child.localPosition = part.Pivot;
                    var filter = child.GetComponent<MeshFilter>();
                    if (!filter) filter = child.gameObject.AddComponent<MeshFilter>();
                    var renderer = child.GetComponent<MeshRenderer>();
                    if (!renderer) renderer = child.gameObject.AddComponent<MeshRenderer>();
                    var mesh = new Mesh { name = name };
                    pending.Add((filter,mesh));
                    mesh.SetVertices(part.Vertices); mesh.subMeshCount = part.Slots.Count;
                    var paint = new List<Material>();
                    int slot = 0;
                    foreach (var entry in part.Slots)
                    {
                        mesh.SetTriangles(entry.Value,slot++,false);
                        paint.Add(Require<Material>(Art+entry.Key+".mat"));
                    }
                    mesh.RecalculateNormals(); mesh.RecalculateBounds();
                    filter.sharedMesh = mesh; renderer.sharedMaterials = paint.ToArray();
                }
                var interior = ship.Find("HangarInterior");
                foreach (var socket in source.Sockets.Where(s => s.parent == "HangarInterior"))
                    Child(interior,socket.name).localPosition = socket.position;
                ValidateTaxiPaths(ship,lift,lower,interior,fighter,bomber);
                foreach (var entry in pending)
                {
                    string path = Art+entry.mesh.name+".asset";
                    var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (existing)
                    {
                        EditorUtility.CopySerialized(entry.mesh,existing);
                        EditorUtility.SetDirty(existing);
                        entry.filter.sharedMesh = existing;
                    }
                    else AssetDatabase.CreateAsset(entry.mesh,path);
                }
                if (!PrefabUtility.SaveAsPrefabAsset(root,PrefabPath))
                    throw new InvalidOperationException("HANGAR01: A2 prefab save failed.");
                AssetDatabase.SaveAssets();
                Debug.Log("HANGAR01: current A2 hangar installed; six taxi paths clear; lift, other meshes and mission scene retained.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
                foreach (var entry in pending)
                    if (entry.mesh && !AssetDatabase.Contains(entry.mesh)) Object.DestroyImmediate(entry.mesh);
            }
        }

        internal static void CheckEditMode()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("HANGAR01: exit Play Mode and wait for compilation.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("HANGAR01: save or discard dirty scenes first.");
        }

        private static Transform Child(Transform parent,string name)
        {
            var child = parent.Find(name);
            if (!child)
            {
                var go = new GameObject(name);
                child = go.transform;
                child.SetParent(parent,false);
            }
            child.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            child.localScale = Vector3.one;
            return child;
        }

        // Validate the actual six role mesh envelopes against the fixed A2
        // geometry before changing any mesh asset. The lift is their support.
        private static void ValidateTaxiPaths(Transform ship,Transform lift,Transform lower,Transform interior,
            GameObject fighter,GameObject bomber)
        {
            var filters = ship.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < 6; i++)
            {
                var role = i == 0 || i == 2 ? bomber : fighter;
                var filter = role.GetComponent<MeshFilter>();
                if (!filter || !filter.sharedMesh) throw new InvalidOperationException("HANGAR01: missing role mesh.");
                Bounds art = filter.sharedMesh.bounds;
                var spawn = interior.Find($"HangarSpawn_{i+1:00}");
                var bay = lift.Find($"VTOL_{i+1:00}");
                if (!spawn) throw new InvalidOperationException("HANGAR01: missing spawn socket.");
                Vector3 start = ship.InverseTransformPoint(spawn.position)-Vector3.up*art.min.y;
                Vector3 finish = lower.localPosition+bay.localPosition-Vector3.up*art.min.y;
                Vector3 min = Vector3.Min(start,finish)+art.min;
                Vector3 max = Vector3.Max(start,finish)+art.max;
                foreach (var fixedFilter in filters)
                {
                    if (!fixedFilter.sharedMesh || fixedFilter.transform == lift || fixedFilter.transform.IsChildOf(lift)) continue;
                    var matrix = ship.worldToLocalMatrix*fixedFilter.transform.localToWorldMatrix;
                    var vertices = fixedFilter.sharedMesh.vertices;
                    for (int j = 0; j < vertices.Length; j++) vertices[j] = matrix.MultiplyPoint3x4(vertices[j]);
                    for (int sub = 0; sub < fixedFilter.sharedMesh.subMeshCount; sub++)
                    {
                        var indices = fixedFilter.sharedMesh.GetTriangles(sub);
                        for (int j = 0; j < indices.Length; j += 3)
                        {
                            Vector3 a=vertices[indices[j]],b=vertices[indices[j+1]],c=vertices[indices[j+2]];
                            Vector3 lo=Vector3.Min(a,Vector3.Min(b,c)),hi=Vector3.Max(a,Vector3.Max(b,c));
                            if (lo.x>max.x || hi.x<min.x || lo.y>max.y || hi.y<min.y || lo.z>max.z || hi.z<min.z) continue;
                            var poly = new List<Vector3>{a,b,c};
                            for (int axis=0;axis<3 && poly.Count>=3;axis++)
                            {
                                poly=Clip(poly,axis,min[axis],1f);
                                poly=Clip(poly,axis,max[axis],-1f);
                            }
                            for (int k=1;k+1<poly.Count;k++)
                                if (Vector3.Cross(poly[k]-poly[0],poly[k+1]-poly[0]).sqrMagnitude>1e-10f)
                                    throw new InvalidOperationException($"HANGAR01: bay {i+1:00} taxi path hits {fixedFilter.name}.");
                        }
                    }
                }
            }
        }

        private static List<Vector3> Clip(List<Vector3> poly,int axis,float edge,float sign)
        {
            var result = new List<Vector3>();
            for (int i=0;i<poly.Count;i++)
            {
                Vector3 a=poly[i],b=poly[(i+1)%poly.Count];
                float da=sign*(a[axis]-edge),db=sign*(b[axis]-edge);
                bool inside=da>=0f,next=db>=0f;
                if (inside) result.Add(a);
                if (inside!=next) result.Add(Vector3.LerpUnclamped(a,b,da/(da-db)));
            }
            return result;
        }

        private static T Require<T>(string path) where T:Object
        {
            var asset=AssetDatabase.LoadAssetAtPath<T>(path);
            return asset ? asset : throw new InvalidOperationException("HANGAR01: missing asset "+path);
        }
    }
}
