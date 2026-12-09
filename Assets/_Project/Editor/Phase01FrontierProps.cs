using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    public static partial class Phase01FrontierAuthoring
    {
        private sealed partial class Author
        {
            private void Operations(Transform root)
            {
                var m = new Phase01SceneryMesh();
                m.Box(Concrete,0,.20f,0,20.8f,.55f,13.2f);
                m.Box(Cream,-2,2.4f,0,15,4.4f,11.8f);
                m.Box(Shade,7,2.1f,1.05f,4.3f,3.8f,9.5f);
                m.Box(Shade,-2,.78f,-5.95f,15.2f,.74f,.17f);
                m.Section(Roof, LightRoof, new[] { XY(-10,4.6f),XY(6,4.6f),XY(6,5.1f),XY(-10,5.85f) },-6.45f,6.45f);
                m.Box(Roof,7.15f,4.18f,1,5.1f,.43f,10.6f);
                m.Box(LightRoof,-6.8f,6.0f,1.1f,3.3f,.33f,2.7f);
                m.Box(Dark,-6.8f,5.78f,1.1f,2.65f,.38f,2.12f);
                m.Box(LightRoof,-1.7f,5.65f,1.1f,3.05f,.33f,2.7f);
                m.Box(Dark,-1.7f,5.43f,1.1f,2.4f,.42f,2.1f);
                m.Box(Concrete,4,0.22f,-6.6f,3.8f,.44f,2.1f);
                m.Box(Dark,4,1.76f,-5.95f,2.35f,2.75f,.15f);
                m.Box(Roof,3.9f,3.66f,-7,4.4f,.24f,2.7f);
                m.Box(Amber,3.9f,3.63f,-8.37f,4.3f,.10f,.13f);
                foreach (var x in new[] {-8.8f,-5.65f,-2.5f,.65f})
                {
                    Window(m,x,2.55f,-5.98f,2.15f,1.18f);
                    Window(m,x,2.55f,5.98f,2.15f,1.18f);
                }
                m.Box(Steel,7.2f,1.65f,-3.82f,2.45f,2.35f,.2f);
                for (int i=0;i<5;i++)
                    m.Box(Shade,7.2f,.9f+i*.38f,-3.94f,2.21f,.09f,.1f);
                m.Box(Equipment,-7,5.84f,4.4f,2.8f,1.1f,1.45f);
                m.Tube(Steel,new Vector3(-7,6.30f,4.4f),new Vector3(-7,10.2f,4.4f),.13f,.06f,6);
                m.Beam(Steel,new Vector3(-8.8f,8.6f,4.4f),new Vector3(-5.4f,8.6f,4.4f),.075f,.075f);
                for (var x=-8.55f; x<-5.6f; x+=.68f)
                    m.Beam(Steel,new Vector3(x,8.6f,3.9f),new Vector3(x,8.6f,4.94f),.06f,.06f);
                m.Box(Concrete,10.5f,.36f,2.5f,1.9f,.62f,4.4f);
                m.Box(Equipment,10.54f,1.20f,2.5f,1.52f,1.77f,3.2f);
                m.Box(Dark,11.32f,1.5f,2.5f,.10f,.82f,2.45f);
                for (var z=1.48f; z<3.6f; z+=.36f)
                    m.Box(Shade,11.40f,1.5f,z,.10f,.70f,.10f);
                Model("OperationsBuilding", "Command office and workshop", root, m);

                for (int i=0;i<2;i++)
                {
                    var mount = new Phase01SceneryMesh();
                    mount.Tube(Dark,new Vector3(0,0,-.08f),new Vector3(0,0,.07f),.86f,.86f,12);
                    mount.Tube(Steel,new Vector3(0,0,.072f),new Vector3(0,0,.12f),.85f,.85f,12);
                    var position = new Vector3(6.65f+i*1.83f,3.05f,-3.88f);
                    var assembly = Group($"Workshop exhaust {i+1}", root, position).transform;
                    assembly.localRotation = Quaternion.Euler(0,180,0);
                    Model("WorkshopFanHousing", "Exhaust housing",assembly,mount);
                    var wheel = new Phase01SceneryMesh();
                    wheel.Tube(Shade,new Vector3(0,0,0),new Vector3(0,0,.15f),.22f,.22f,8);
                    for (int b=0;b<5;b++)
                    {
                        var turn = Quaternion.Euler(0,0,b*72f);
                        wheel.Box(LightRoof,turn*new Vector3(.10f,.42f,.08f),new Vector3(.24f,.55f,.08f),
                            turn*Quaternion.Euler(0,0,19));
                    }
                    var fan = Model("WorkshopFanRotor","Exhaust rotor",assembly,wheel,Vector3.forward*.14f);
                    fan.gameObject.AddComponent<SceneryMotion>().Configure(SceneryMotion.Motion.Rotate,Vector3.forward,218f+i*47f);
                }
            }

            private void Window(Phase01SceneryMesh m,float x,float y,float z,float w,float h)
            {
                var sign = Mathf.Sign(z);
                m.Box(Dark,x,y,z,w+.14f,h+.16f,.10f);
                m.Box(DeepGlass,x,y,z+sign*.063f,w,h,.07f);
                m.Box(Glass,x-w*.25f,y+h*.09f,z+sign*.108f,w*.29f,h*.63f,.033f);
                m.Box(Steel,x,y,z+sign*.108f,.08f,h,.055f);
                m.Box(LightConcrete,x,y-h*.5f-.10f,z+sign*.11f,w+.25f,.15f,.25f);
            }

            private void FuelPoint(Transform root)
            {
                var m = new Phase01SceneryMesh();
                m.Box(Concrete,0,.12f,0,14,.32f,8.2f);
                foreach (float x in new[] {-4.2f, .8f})
                {
                    var a = new Vector3(x,1.62f,-2.8f);
                    var b = new Vector3(x,1.62f,2.3f);
                    m.Tube(Roof,a,b,1.26f,1.26f,12);
                    m.Tube(LightRoof,a-Vector3.forward*.38f,a,.78f,1.26f,12);
                    m.Tube(LightRoof,b,b+Vector3.forward*.38f,1.26f,.78f,12);
                    foreach (float z in new[] {-1.95f,1.45f})
                    {
                        m.Tube(Steel,new Vector3(x,1.62f,z),new Vector3(x,1.62f,z+.14f),1.31f,1.31f,12);
                        m.Box(Steel,x,.47f,z,2.45f,.68f,.47f);
                    }
                    m.Tube(Steel,new Vector3(x,2.75f,-.5f),new Vector3(x,3.33f,-.5f),.25f,.19f,8);
                    m.Box(Amber,x,1.68f,-3.21f,.72f,.62f,.10f);
                    m.Box(Dark,x,1.68f,-3.277f,.23f,.16f,.065f);
                }
                m.Box(Equipment,4.52f,1.14f,.54f,2.0f,1.85f,1.40f);
                m.Box(DeepGlass,4.49f,1.43f,-.21f,1.1f,.45f,.11f);
                m.Box(Orange,4.5f,.31f,-1.4f,3.3f,.34f,.65f);
                for (int i=0;i<3;i++)
                {
                    float x=3.12f+i*1.34f;
                    m.Tube(Amber,new Vector3(x,.3f,-2),new Vector3(x,1.24f,-2),.12f,.12f,8);
                }
                Model("FuelPoint", "Bunded tanks, pump and bollards", root, m);
            }

            private void ServiceTruck(Transform root, bool fire)
            {
                var name = fire ? "CrashTender" : "FuelTender";
                var trim = fire ? Red : Equipment;
                var m = new Phase01SceneryMesh();
                m.Box(Steel,0,.64f,0,2.96f,.47f,7.34f);
                m.Box(trim,0,1.36f,2.19f,2.95f,1.17f,2.52f);
                m.Section(trim,trim,new[] { XY(-1.48f,1.80f),XY(1.48f,1.80f),XY(1.25f,3.09f),XY(-1.25f,3.09f) },1.18f,2.59f);
                m.Box(DeepGlass,0,2.47f,2.61f,2.28f,.8f,.11f);
                m.Box(Glass,-.57f,2.52f,2.68f,.93f,.58f,.065f);
                m.Box(Steel,0,2.42f,2.70f,.12f,.87f,.08f);
                m.Box(trim,0,1.73f,3.06f,2.97f,.46f,.95f);
                m.Box(Dark,0,1.41f,3.52f,1.28f,.49f,.11f);
                m.Box(Steel,0,.94f,3.57f,3.19f,.32f,.31f);
                foreach (int side in new [] { -1, 1 })
                {
                    m.Box(DeepGlass,side*1.405f,2.46f,1.89f,.085f,.66f,1.06f);
                    m.Box(White,side*1.15f,1.51f,3.52f,.54f,.24f,.12f);
                    m.Box(Dark,side*1.47f,1.11f,1.48f,.33f,.21f,.92f);
                    foreach (float axle in new[] {-2.7f,-1.18f,2.18f})
                    {
                        var a = new Vector3(side*1.26f,.58f,axle);
                        m.Tube(Rubber,a,a+Vector3.right*side*.49f,.58f,.56f,12);
                        m.Tube(Steel,a+Vector3.right*side*.48f,a+Vector3.right*side*.54f,.29f,.27f,10);
                    }
                }
                if (fire)
                {
                    m.Box(Red,0,1.67f,-1.54f,3.12f,1.70f,4.26f);
                    m.Box(White,0,2.39f,-1.54f,3.22f,.22f,4.34f);
                    foreach (int side in new[] {-1,1})
                    {
                        m.Box(Shade,side*1.59f,1.67f,-1.50f,.12f,.87f,3.55f);
                        for (int j=0;j<4;j++) m.Box(Steel,side*1.66f,1.36f+j*.19f,-1.5f,.08f,.055f,3.43f);
                    }
                    m.Box(Steel,0,2.65f,-1.88f,1.16f,.29f,2.61f);
                    m.Box(Equipment,0,2.94f,-.6f,1.24f,.47f,1.24f);
                }
                else
                {
                    var a=new Vector3(0,2.0f,-3.10f); var b=new Vector3(0,2.0f,.65f);
                    m.Tube(LightConcrete,a,b,1.16f,1.16f,12);
                    m.Tube(Concrete,a-Vector3.forward*.38f,a,.71f,1.16f,12);
                    m.Tube(Concrete,b,b+Vector3.forward*.30f,1.16f,.74f,12);
                    foreach (float z in new[] {-2.61f,.06f}) m.Tube(Steel,new Vector3(0,2,z),new Vector3(0,2,z+.18f),1.19f,1.19f,12);
                    m.Box(Equipment,0,3.18f,-1.22f,.75f,.29f,.83f);
                    m.Box(Orange,0,1.50f,-3.50f,.68f,.31f,.10f);
                    m.Box(Equipment,1.34f,1.14f,-1.98f,.54f,.43f,2.8f);
                }
                m.Box(Steel,0,3.10f,1.8f,1.52f,.15f,.41f);
                var lamp = new Phase01SceneryMesh();
                lamp.Box(Amber,-.47f,0,0,.50f,.24f,.36f);
                lamp.Box(Amber,.47f,0,0,.50f,.24f,.36f);
                m.Box(Orange,-.47f,3.22f,1.80f,.44f,.13f,.31f);
                m.Box(Orange,.47f,3.22f,1.80f,.44f,.13f,.31f);
                Model(name, fire ? "Rescue body, cabinets and wheels" : "Cab, tank and service rig", root, m);
                var beacon = Model("TenderBeacon","Beacon flash",root,lamp,new Vector3(0,3.27f,1.8f));
                beacon.shadowCastingMode = ShadowCastingMode.Off;
                beacon.gameObject.AddComponent<SceneryMotion>().Configure(SceneryMotion.Motion.Beacon, Vector3.up,
                    fire ? .25f : 1.5f, beacon);
            }

            private void Flag(Transform root)
            {
                var m = new Phase01SceneryMesh();
                m.Box(Concrete,0,.18f,0,1.72f,.43f,1.72f);
                m.Tube(Steel,new Vector3(0,.35f,0),new Vector3(0,9.8f,0),.15f,.092f,8);
                m.Tube(Amber,new Vector3(0,9.7f,0),new Vector3(0,9.95f,0),.18f,.095f,8);
                Model("FrontierFlagMast", "Mast and plinth", root, m);
                var cloth = Group("Flag heading",root,new Vector3(.11f,7.15f,0));
                cloth.transform.localEulerAngles = new Vector3(0,-29,0);
                cloth.AddComponent<SceneryMotion>().Configure(SceneryMotion.Motion.Breeze,Vector3.up,8f);
                var flag = new Phase01SceneryMesh();
                for (int i=0;i<13;i++)
                    for (int j=0;j<5;j++)
                    {
                        Vector3 Point(int s, int v)
                        {
                            var t=s/13f;
                            return new Vector3(4.5f*t, .46f*v-.37f*t, .085f*Mathf.Sin(7*t)*t);
                        }
                        var a=Point(i,j); var b=Point(i+1,j); var c=Point(i+1,j+1); var d=Point(i,j+1);
                        var color = i is >= 3 and <= 6 && j is >= 1 and <= 3 ? White : (j == 0 ? Amber : Roof);
                        flag.Quad(color,a,b,c,d);
                        flag.Quad(color,d,c,b,a);
                    }
                var mesh = Model("FrontierFlagCloth","Flag",cloth.transform,flag);
                mesh.gameObject.AddComponent<SceneryCloth>().Configure(4.5f,.51f);
            }

            private void Windsock(Transform root)
            {
                var m = new Phase01SceneryMesh();
                m.Box(Concrete,0,.20f,0,1.6f,.37f,1.6f);
                m.Tube(Steel,new Vector3(0,.33f,0),new Vector3(0,6.05f,0),.14f,.083f,8);
                m.Tube(Red,new Vector3(0,5.56f,0),new Vector3(0,6.28f,0),.14f,.14f,8);
                Model("WindsockMast","Mast and bearing",root,m);
                var spindle = Group("Wind heading",root,new Vector3(0,6.08f,0));
                spindle.AddComponent<SceneryMotion>().Configure(SceneryMotion.Motion.Breeze, Vector3.up, 16f);
                var sock = new Phase01SceneryMesh();
                for (int i=0;i<10;i++)
                    for (int n=0;n<8;n++)
                    {
                        Vector3 P(int s,int j)
                        {
                            var t = s/10f;
                            var a = Mathf.PI*.25f*j;
                            var r = Mathf.Lerp(.67f,.23f,t);
                            return new Vector3(.16f+t*3.8f,Mathf.Cos(a)*r-.75f*t*t,Mathf.Sin(a)*r);
                        }
                        var a=P(i,n); var b=P(i+1,n); var c=P(i+1,n+1); var d=P(i,n+1);
                        var mat = i/2%2==0 ? Orange : White;
                        sock.Quad(mat,a,d,c,b);
                        sock.Quad(mat,b,c,d,a);
                    }
                var mouth = new Phase01SceneryMesh();
                for (int i=0;i<8;i++)
                {
                    var a = Mathf.PI*.25f*i;
                    var b = a + Mathf.PI*.25f;
                    mouth.Beam(Steel,new Vector3(.16f,.67f*Mathf.Cos(a),.67f*Mathf.Sin(a)),
                        new Vector3(.16f,.67f*Mathf.Cos(b),.67f*Mathf.Sin(b)),.095f,.095f);
                }
                mouth.Beam(Steel,Vector3.zero,new Vector3(.16f,-.65f,0),.075f,.075f);
                Model("WindsockRing","Mouth ring",spindle.transform,mouth);
                var fabric = Model("WindsockFabric","Windsock",spindle.transform,sock);
                fabric.gameObject.AddComponent<SceneryCloth>().Configure(4f,.38f);
            }

            private void Gate(Transform root)
            {
                var m = new Phase01SceneryMesh();
                m.Box(Concrete,7.15f,.11f,-2.8f,5.6f,.3f,4.4f);
                m.Box(Cream,7.15f,1.62f,-2.8f,4.25f,2.9f,3.2f);
                m.Box(Roof,7.05f,3.24f,-2.8f,5.1f,.32f,3.95f);
                Window(m,7.15f,2.13f,-4.43f,2.45f,.85f);
                m.Box(DeepGlass,4.99f,2.10f,-2.8f,.18f,.99f,1.96f);
                m.Box(Concrete,4.47f,.18f,-2.8f,1.1f,.36f,1.9f);
                m.Box(Orange,4.65f,.68f,.10f,.45f,1.27f,.54f);
                m.Beam(White,new Vector3(4.65f,1.25f,.1f),new Vector3(-2.1f,3.66f,.1f),.15f,.17f);
                for (int i=0;i<3;i++)
                {
                    var a=Vector3.Lerp(new Vector3(4.65f,1.25f,.10f),new Vector3(-2.1f,3.66f,.10f),.15f+i*.3f);
                    m.Beam(Orange,a,a+new Vector3(-.44f,.16f,0),.17f,.20f);
                }
                foreach (var side in new[] {-1,1})
                {
                    for (int i=0;i<4;i++)
                    {
                        float x=side*(4.6f+i*3.6f);
                        m.Box(Steel,x,1.02f,.24f,.14f,2.0f,.14f);
                        if (i==3) continue;
                        for (var y=.38f;y<1.9f;y+=.48f)
                            m.Beam(Steel,new Vector3(x,y,.24f),new Vector3(x+side*3.6f,y,.24f),.048f,.048f);
                    }
                }
                Model("GateAndFence","Gatehouse, barrier and fence wings",root,m);
            }

            private void ParkedKestrel(Transform root)
            {
                var source = Asset<GameObject>(Project+"Prefabs/Aircraft/PlayerKestrel_Combat.prefab");
                var model = source.transform.Find("JetVisual/Kestrel/KestrelModel");
                var parts = model.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.enabled).ToArray();
                var bounds = parts[0].bounds;
                foreach (var r in parts) bounds.Encapsulate(r.bounds);
                var rise = .85f - bounds.min.y;
                // Keep the authored model and livery, merging the stationary airframe by material.
                var sections = parts.SelectMany(renderer =>
                {
                    var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                    var matrix = Matrix4x4.Translate(Vector3.up*rise) * source.transform.worldToLocalMatrix *
                        renderer.transform.localToWorldMatrix;
                    return renderer.sharedMaterials.Select((material,slot) =>
                        (material, part:new CombineInstance { mesh=mesh, subMeshIndex=slot, transform=matrix }));
                }).GroupBy(entry=>entry.material).ToArray();
                var materialMeshes = new List<Mesh>();
                try
                {
                    foreach (var section in sections)
                    {
                        var mesh = new Mesh();
                        materialMeshes.Add(mesh);
                        mesh.CombineMeshes(section.Select(entry=>entry.part).ToArray());
                    }
                    var airframe = new Mesh();
                    airframe.CombineMeshes(materialMeshes.Select(mesh=>new CombineInstance { mesh=mesh }).ToArray(),
                        mergeSubMeshes:false, useMatrices:false);
                    Render("Kestrel airframe",root,PersistMesh("ParkedKestrelAirframe",airframe),
                        sections.Select(section=>section.Key).ToArray());
                }
                finally
                {
                    foreach (var mesh in materialMeshes) UnityEngine.Object.DestroyImmediate(mesh);
                }
                var gear = new Phase01SceneryMesh();
                foreach (var axle in new[] { new Vector3(0,.38f,2.45f),new Vector3(-1.42f,.44f,-1.58f),new Vector3(1.42f,.44f,-1.58f) })
                {
                    var radius = axle.y;
                    gear.Beam(Steel,axle,axle+new Vector3(.12f,.90f,-.27f),.15f,.16f);
                    gear.Tube(Rubber,axle-Vector3.right*.17f,axle+Vector3.right*.17f,radius,radius,10);
                    gear.Tube(Shade,axle+Vector3.right*.17f,axle+Vector3.right*.21f,radius*.53f,radius*.53f,10);
                    gear.Box(Amber,axle.x,.085f,axle.z+.50f,.51f,.17f,.20f);
                }
                Model("ParkedKestrelGear","Landing gear and chocks",root,gear);
            }
        }
    }
}
