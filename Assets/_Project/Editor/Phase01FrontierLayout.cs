using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace AirCombat
{
    public static partial class Phase01FrontierAuthoring
    {
        private sealed partial class Author
        {
            public GameObject Airbase()
            {
                var movement = SavePrefab("FrontierMovementArea", RunwayAndApron);
                var command = SavePrefab("FrontierOperations", Operations);
                var fuel = SavePrefab("FrontierFuelPoint", FuelPoint);
                var tanker = SavePrefab("FrontierFuelTender", t => ServiceTruck(t, false));
                var rescue = SavePrefab("FrontierCrashTender", t => ServiceTruck(t, true));
                var windsock = SavePrefab("FrontierWindsock", Windsock);
                var flag = SavePrefab("FrontierFlag", Flag);
                var gate = SavePrefab("FrontierGate", Gate);
                var aircraft = SavePrefab("FrontierParkedKestrel", ParkedKestrel);
                var hangar = LockedModel("Arched aircraft shelter", "FrontierFlightShelter");
                var tug = LockedModel("Tow tractor", "FrontierTowTractor");

                return SavePrefab(Frontier, root =>
                {
                    var flightline = Group("Airside", root).transform;
                    On(movement, flightline, 0, 0, y: 0);
                    On(hangar, flightline, -46, 41);
                    On(aircraft, flightline, -17, 24, 180);
                    On(aircraft, flightline, 1, 24, 180);
                    On(aircraft, flightline, 23, 31, 205);
                    On(tug, flightline, -34, 20, 72);
                    On(windsock, flightline, -69, -46, -22, Ground(-69,-46) + .04f);
                    Group("M01 takeoff reference", flightline, new Vector3(-95, Deck, -25)).transform.localRotation =
                        Quaternion.Euler(0, 90, 0);
                    Group("M01 landing threshold reference", flightline, new Vector3(120, Deck, -25)).transform.localRotation =
                        Quaternion.Euler(0, 270, 0);

                    var operations = Group("Operations and emergency response", root).transform;
                    On(command, operations, 58, 18);
                    On(rescue, operations, 47, 7, 248);
                    On(flag, operations, 70, 5, 28);
                    Existing(Project + "Prefabs/AirfieldRadar", operations, 91, Ground(91,39), 39, 38, .90f);
                    Existing(Project + "Prefabs/Environment/Base/CQ01_CrewQuarters", operations, 73, Deck, 42, 0, .74f);
                    Existing(FieldSites + "ENV04_D_Generator", operations, 87, Deck, 27, 16, .95f);

                    var service = Group("Fuel, storage and access", root).transform;
                    On(fuel, service, -13, 49);
                    On(tanker, service, -27, 51, 90);
                    Existing(Project + "Prefabs/Environment/WH03_SupplyShelter", service, 12, Deck, 52, 180, .80f);
                    On(gate, service, 105, 26, 90, Ground(105,26) + .12f);
                    Existing(FieldSites + "ENV04_E_Pallet", service, 25, Deck, 53, -8, .83f);
                });
            }

            public void FrontierLandscape()
            {
                var previous = terrain.Find("Limestone ledges");
                if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
                var ledges = Group("Limestone ledges",terrain).transform;
                Outcrop("CL06_F_Shoulder",-31,68,new Vector3(24,7.2f,13),-13);
                Outcrop("CL06_H_Slab",-15,75,new Vector3(34,10.5f,15),-22);
                Outcrop("CL06_D_Buttress",2,80,new Vector3(27,8.4f,11),159);
                Outcrop("CL06_F_Shoulder",14,76,new Vector3(13,4.2f,9),-12);

                void Outcrop(string name,float x,float z,Vector3 size,float yaw)
                {
                    var source = Asset<GameObject>(Project+"Prefabs/Environment/Cliffs/"+name+".prefab");
                    var renderer = source.GetComponentsInChildren<MeshRenderer>().Single();
                    var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                    var dimensions = mesh.bounds.size;
                    var scale = new Vector3(size.x/dimensions.x,size.y/dimensions.y,size.z/dimensions.z);
                    var pivot = Group("Limestone shelf",ledges,new Vector3(x,Ground(x,z)-.48f,z));
                    pivot.transform.localRotation = Quaternion.Euler(0,yaw,0);
                    var materials = Enumerable.Range(0,mesh.subMeshCount)
                        .Select(i => i%4 == 2 ? paint(29) : (i%2 == 0 ? LightConcrete : Concrete)).ToArray();
                    var rock = Render("Faceted rock",pivot.transform,mesh,materials,
                        -Vector3.Scale(new Vector3(mesh.bounds.center.x,mesh.bounds.min.y,mesh.bounds.center.z),scale));
                    rock.transform.localScale = scale;
                }
            }

            private GameObject LockedModel(string sourceName, string outputName)
            {
                // Use the source prefab, applying only the approved bindings captured for the reference instance.
                var references = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()
                    .SelectMany(r => r.GetComponentsInChildren<MeshRenderer>(true));
                var source = Asset<GameObject>(Verdant + sourceName + ".prefab");
                var sourceMesh = source.GetComponent<MeshFilter>().sharedMesh;
                var approved = references.FirstOrDefault(r => r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh == sourceMesh);
                if (!approved)
                {
                    var locked = UnityEditor.SceneManagement.EditorSceneManager.OpenPreviewScene(Locked);
                    try
                    {
                        approved = locked.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MeshRenderer>(true))
                            .First(r => r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh == sourceMesh);
                        return ApprovedVariant();
                    }
                    finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(locked); }
                }
                return ApprovedVariant();

                GameObject ApprovedVariant() => SavePrefab(outputName, root =>
                {
                    var model = Place(source, root, Vector3.zero);
                    var renderer = model.GetComponent<MeshRenderer>();
                    renderer.sharedMaterials = approved.sharedMaterials;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                });
            }

            private void RunwayAndApron(Transform root)
            {
                var pavement = new Phase01SceneryMesh();
                pavement.Floor(Shoulder, -123, -39.5f, 123, -10.5f, .09f);
                pavement.Floor(Asphalt, -120, -37, 120, -13, .14f);
                pavement.Floor(Resurface, -110, -30, 106, -22, .151f);
                pavement.Floor(Road, -65, 5, 34, 58, .12f);
                pavement.Floor(Concrete, -62, 7, 32, 47, .17f);
                pavement.Floor(Concrete, -62, 47, -41, 54, .17f);
                pavement.Floor(Concrete, -41, 47, 28, 58, .17f);
                pavement.Floor(Concrete, 28, 47, 32, 54, .17f);
                pavement.Floor(Road, 36, 1, 95, 29, .13f);
                pavement.Floor(Concrete, 40, 4, 78, 26, .176f);
                pavement.Floor(Shoulder, 61, 32, 96, 51, .12f);
                var westTaxi = new[] { XY(-105,-17), XY(-97,-5), XY(-87,1), XY(-72,5), XY(-51,16) };
                var eastTaxi = new[] { XY(42,-17), XY(37,-6), XY(28,0), XY(17,9), XY(12,13) };
                var service = new[] { XY(24,44), XY(34,39), XY(44,34), XY(48,23), XY(63,17), XY(84,19),
                    XY(106,26), XY(121,33), XY(137,46), XY(152,63), XY(187,79) };
                foreach (var taxi in new[] { westTaxi, eastTaxi })
                {
                    Ribbon(pavement, Shoulder, taxi, 15, .108f);
                    Ribbon(pavement, Asphalt, taxi, 11, .145f);
                }
                Ribbon(pavement, Shoulder, service, 10.5f, .11f, true);
                Ribbon(pavement, Road, service, 8, .155f, true);
                Model("AirsideSurfaces", "Runway, apron and access", root, pavement);

                var marking = new Phase01SceneryMesh();
                var bays = new Phase01SceneryMesh();
                const float y = .188f;
                for (int x = -76; x <= 76; x += 19)
                    marking.Floor(White, x-4.1f, -25.46f, x+4.1f, -24.54f, y);
                foreach (int side in new [] { -1, 1 })
                {
                    var z = -25 + 11 * side;
                    marking.Floor(White, -113, z-.20f, -107, z+.20f, y);
                    marking.Floor(White, -80, z-.20f, 14, z+.20f, y);
                    marking.Floor(White, 57, z-.20f, 113, z+.20f, y);
                    for (int i = 0; i < 3; i++)
                    {
                        var thresholdZ = -25 + side * (2.1f + i*3.1f);
                        marking.Floor(White,-117,thresholdZ-.54f,-109,thresholdZ+.54f,y);
                        marking.Floor(White,109,thresholdZ-.54f,117,thresholdZ+.54f,y);
                    }
                    marking.Floor(White,-88,-25+side*7-.65f,-82,-25+side*7+.65f,y);
                    marking.Floor(White,82,-25+side*7-.65f,88,-25+side*7+.65f,y);
                }
                RunwayNumber(marking, "12", -101, false, y);
                RunwayNumber(marking, "30", 101, true, y);
                foreach (var taxi in new[] { westTaxi, eastTaxi })
                    Ribbon(marking, Amber, taxi, .41f, .195f);
                marking.Floor(Amber, -55, 11, 18, 11.46f, .195f);
                foreach (var x in new[] { -17f, 1f })
                    ParkingBay(bays, marking, x, 24, 8, 8);
                ParkingBay(bays, marking, 23, 31, 8, 8);
                Model("KestrelParkingBays", "Parking bay surface",root,bays)
                    .shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                marking.Floor(White, -58, 29, -35, 29.30f, .192f);
                for (int i=0;i<5;i++)
                    marking.Floor(Amber, -58+i*4.8f, 27.1f, -55.4f+i*4.8f, 27.48f, .192f);
                for (int i=0; i<5; i++)
                    marking.Floor(paint(30), -62+i*18, 31.9f, -61.91f+i*18, 54, .184f);
                marking.Floor(paint(30), -62, 35, -37, 35.10f, .184f);
                marking.Floor(paint(30), -33, 35, 13, 35.10f, .184f);
                Model("AirfieldMarkings", "Airfield markings and concrete joints", root, marking)
                    .shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                var lighting = new Phase01SceneryMesh();
                for (int x = -118; x <= 118; x += 14)
                {
                    EdgeLamp(lighting, x, -38.2f, White);
                    if (Mathf.Abs(x+101) > 12 && Mathf.Abs(x-41) > 11)
                        EdgeLamp(lighting, x, -11.8f, White);
                }
                foreach (var p in new[] { XY(-96,-3),XY(-83,8),XY(-72,11),XY(43,-5),XY(32,4),XY(27,11) })
                    EdgeLamp(lighting, p.x, p.y, Blue);
                foreach (var x in new[] { -59f, 30f, 78f })
                    Floodlight(lighting, x, x > 40 ? 24 : 43);
                Model("AirsideLights", "Edge markers and apron floodlights", root, lighting);
            }

            private void ParkingBay(Phase01SceneryMesh bays, Phase01SceneryMesh m, float x, float z, float w, float d)
            {
                bays.Floor(Shade, x-w, z-d, x+w, z+d, .185f);
                m.Floor(White, x-w, z-d, x-w+.31f, z+d, .192f);
                m.Floor(White, x+w-.31f, z-d, x+w, z+d, .192f);
                m.Floor(White, x-w, z+d-.30f, x+w, z+d, .192f);
                m.Floor(Amber, x-.19f, z-d-4.6f, x+.19f, z+3, .197f);
                m.Floor(Amber, x-2.4f, z+3, x+2.4f, z+3.38f, .197f);
            }

            private void RunwayNumber(Phase01SceneryMesh m, string number, float x, bool reverse, float y)
            {
                var segments = new[] { "abcedf", "bc", "abged", "abgcd" };
                var lines = new[] { (0f,2f,2f,2f), (2f,1f,2f,2f), (2f,0f,2f,1f), (0f,0f,2f,0f),
                    (0f,0f,0f,1f), (0f,1f,0f,2f), (0f,1f,2f,1f) };
                var sign = reverse ? -1f : 1f;
                for (int i=0; i<number.Length; i++)
                    foreach (var c in segments[number[i]-'0'])
                    {
                        var (a,b,d,e) = lines[c-'a'];
                        var x0 = x + sign * (b-1f) * 2.45f;
                        var x1 = x + sign * (e-1f) * 2.45f;
                        var z0 = -25 - sign * ((i-.5f)*4.5f + a*1.35f-1.35f);
                        var z1 = -25 - sign * ((i-.5f)*4.5f + d*1.35f-1.35f);
                        m.Floor(White,Mathf.Min(x0,x1)-.32f,Mathf.Min(z0,z1)-.32f,
                            Mathf.Max(x0,x1)+.32f,Mathf.Max(z0,z1)+.32f,y);
                    }
            }

            private void EdgeLamp(Phase01SceneryMesh m, float x, float z, Material lens)
            {
                m.Box(Steel, x,.18f,z,.51f,.20f,.51f);
                m.Box(lens, x,.36f,z,.29f,.22f,.29f);
            }

            private void Floodlight(Phase01SceneryMesh m, float x, float z)
            {
                m.Box(Concrete,x,.33f,z,1.3f,.61f,1.3f);
                m.Tube(Steel,new Vector3(x,.41f,z),new Vector3(x,7.8f,z),.19f,.12f,6);
                m.Box(Steel,x,7.73f,z,1.9f,.22f,.48f);
                for (var offset = -.64f; offset < 1f; offset += 1.28f)
                {
                    m.Box(Dark,x+offset,7.74f,z-.27f,.76f,.47f,.60f);
                    m.Box(LightConcrete,x+offset,7.71f,z-.583f,.59f,.27f,.07f);
                }
            }

            private static Vector2 XY(float x, float z) => new Vector2(x, z);

            private void Ribbon(Phase01SceneryMesh mesh, Material material, Vector2[] controls,
                float width, float y, bool followGround = false)
            {
                var samples = new List<Vector2>();
                for (int i=0; i < controls.Length-1; i++)
                {
                    var a = controls[Mathf.Max(0, i-1)]; var b = controls[i];
                    var c = controls[i+1]; var d = controls[Mathf.Min(controls.Length-1, i+2)];
                    var steps = Mathf.CeilToInt(Vector2.Distance(b,c)/3f);
                    for (int s=0; s<steps; s++)
                    {
                        float t = (float)s/steps;
                        samples.Add(.5f*((2*b) + (-a+c)*t + (2*a-5*b+4*c-d)*t*t + (-a+3*b-3*c+d)*t*t*t));
                    }
                }
                samples.Add(controls.Last());
                Vector3 Side(int i, float sign)
                {
                    var dir = (samples[Mathf.Min(samples.Count-1, i+1)] - samples[Mathf.Max(0, i-1)]).normalized;
                    var p = samples[i] + new Vector2(-dir.y,dir.x) * (width*.5f*sign);
                    return new Vector3(p.x, (followGround ? Ground(p.x,p.y) : 0f) + y, p.y);
                }
                for (int i=1;i<samples.Count;i++)
                    mesh.Quad(material, Side(i-1,-1), Side(i-1,1), Side(i,1), Side(i,-1));
            }
        }
    }
}
