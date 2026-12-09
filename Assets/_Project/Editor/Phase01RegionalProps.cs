using UnityEngine;

namespace AirCombat
{
    public static partial class Phase01FrontierAuthoring
    {
        private sealed partial class Author
        {
            private void RepairShop(Transform root)
            {
                var m=new Phase01SceneryMesh();
                m.Box(Concrete,0,.15f,0,20.5f,.38f,13.3f);
                m.Box(Cream,-2.35f,2.77f,0,15,5.25f,11.8f);
                m.Box(Shade,7.25f,2.18f,.52f,4.2f,4.13f,9.7f);
                Gable(m,Roof,Cream,15.9f,12.85f,5.47f,6.65f,-2.35f);
                m.Box(LightRoof,7.25f,4.39f,.48f,4.72f,.26f,10.45f);
                for(int bay=0;bay<2;bay++)
                {
                    float x=-6.1f+7.25f*bay;
                    m.Box(Steel,x,2.24f,-5.95f,5.24f,4.34f,.19f);
                    m.Box(Shade,x,2.22f,-6.11f,4.59f,3.8f,.14f);
                    for(int i=0;i<8;i++) m.Box(Concrete,x,.56f+i*.46f,-6.21f,4.56f,.067f,.11f);
                    m.Box(Roof,x,4.48f,-6.38f,5.44f,.24f,.83f);
                    m.Box(Orange,x-2.55f,.52f,-6.48f,.24f,1.04f,.25f);
                    m.Box(Orange,x+2.55f,.52f,-6.48f,.24f,1.04f,.25f);
                }
                Window(m,7.4f,2.45f,-4.42f,2.75f,1.11f);
                foreach (var x in new[]{-7f,-3f,1f}) Window(m,x,3.1f,5.98f,2.7f,1.03f);
                m.Tube(Steel,new Vector3(-7.12f,5.62f,3.0f),new Vector3(-7.12f,7.56f,3.0f),.30f,.30f,8);
                m.Tube(Shade,new Vector3(-7.12f,7.51f,3.0f),new Vector3(-7.12f,7.71f,3.0f),.42f,.34f,8);
                Model("RegionalRepairShop","Two-bay repair workshop",root,m);
            }

            private void WaterTower(Transform root)
            {
                var m=new Phase01SceneryMesh();
                Vector3 Y(float y)=>new Vector3(0,y,0);
                Lattice(m,5.0f,3.85f,12.15f,4);
                m.Tube(Steel,Y(.12f),Y(12.4f),.35f,.35f,8);
                m.Tube(Roof,Y(11.9f),Y(13.42f),1.2f,3.63f,12);
                m.Tube(LightRoof,Y(13.42f),Y(16.22f),3.63f,3.63f,12);
                m.Tube(Roof,Y(16.22f),Y(17.37f),3.63f,.59f,12);
                m.Tube(Cream,Y(15.10f),Y(15.45f),3.66f,3.66f,12);
                m.Tube(Steel,Y(17.32f),Y(17.59f),.52f,.42f,10);
                Model("RegionalWaterTower","Braced steel frame and elevated tank",root,m);
            }

            private void WindTurbine(Transform root)
            {
                var m=new Phase01SceneryMesh();
                Vector3 Y(float y)=>new Vector3(0,y,0);
                m.Tube(Concrete,Y(0),Y(.45f),3.1f,3.05f,12);
                m.Tube(LightConcrete,Y(.42f),Y(24.4f),1.05f,.52f,12);
                m.Tube(Shade,Y(.45f),Y(2.35f),1.08f,1.04f,12);
                m.Box(Dark,0,1.34f,-1.03f,.62f,1.50f,.12f);
                m.Tube(Cream,new Vector3(0,24.3f,-1.22f),new Vector3(0,24.30f,2.05f),.79f,.69f,10);
                m.Tube(Shade,new Vector3(0,24.3f,2.04f),new Vector3(0,24.3f,2.28f),.69f,.37f,10);
                Model("WindTurbineTower","Tapered mast and nacelle",root,m);
                var blades=new Phase01SceneryMesh();
                blades.Tube(Cream,Vector3.forward*.2f,Vector3.back*.72f,.67f,.33f,10);
                for(int i=0;i<3;i++)
                {
                    var q=Quaternion.Euler(0,0,i*120f);
                    var a=q*new Vector3(-.25f,.40f,-.08f);
                    var b=q*new Vector3(.35f,.40f,.12f);
                    var c=q*new Vector3(.76f,2.57f,.17f);
                    var d=q*new Vector3(.11f,9.28f,.08f);
                    var e=q*new Vector3(-.12f,9.43f,.04f);
                    var f=q*new Vector3(-.38f,2.24f,-.10f);
                    var seam=q*new Vector3(.13f,2.35f,-.26f);
                    blades.Quad(Shade,a,b,c,seam);
                    blades.Quad(Cream,a,seam,c,f);
                    blades.Quad(Cream,f,c,d,e);
                    blades.Quad(Cream,a,f,c,b);
                    blades.Quad(LightConcrete,f,e,d,c);
                }
                var rotor=Model("WindTurbineRotor","Three tapered blades",root,blades,new Vector3(0,24.30f,-1.28f));
                rotor.gameObject.AddComponent<SceneryMotion>().Configure(SceneryMotion.Motion.Rotate,Vector3.forward,48f);
            }

            private void FuelStop(Transform root)
            {
                var m=new Phase01SceneryMesh();
                m.Box(Concrete,0,.11f,0,18.3f,.23f,15f);
                m.Box(Cream,-3,1.83f,3.72f,10.6f,3.45f,5.75f);
                m.Box(Roof,-3,3.69f,3.72f,11.2f,.37f,6.31f);
                Window(m,-4.63f,2.01f,.80f,3.90f,1.28f);
                m.Box(Dark,-.50f,1.50f,.72f,1.52f,2.52f,.19f);
                m.Box(Concrete,3.67f,.27f,-2.04f,6.05f,.46f,1.72f);
                m.Box(Cream,3.56f,4.27f,-2.08f,10.7f,.44f,6.68f);
                m.Box(Roof,3.56f,4.37f,-5.45f,10.66f,.32f,.11f);
                m.Box(Roof,3.56f,4.37f,1.27f,10.66f,.32f,.11f);
                m.Box(Orange,3.56f,4.18f,-5.50f,10.67f,.10f,.12f);
                foreach (var x in new[]{-.45f,7.57f})
                {
                    m.Box(Steel,x,2.26f,-2.04f,.29f,3.97f,.29f);
                    m.Box(Equipment,x,.68f,-2.04f,.64f,.65f,.65f);
                }
                foreach(var x in new[]{1.9f,5.10f})
                {
                    m.Box(Roof,x,1.19f,-2.02f,.87f,1.56f,.89f);
                    m.Box(White,x,1.60f,-2.52f,.65f,.48f,.14f);
                    m.Box(DeepGlass,x,1.60f,-2.60f,.48f,.29f,.08f);
                    m.Beam(Rubber,new Vector3(x+.42f,1.65f,-2.39f),new Vector3(x+.62f,.72f,-2.16f),.079f,.081f);
                }
                m.Box(Steel,-7.72f,2.97f,-4.84f,.19f,5.87f,.21f);
                m.Box(Roof,-7.72f,5.27f,-4.84f,1.72f,1.06f,.32f);
                m.Box(Amber,-7.72f,5.28f,-5.03f,1.12f,.29f,.10f);
                Model("RoadsideFuelStop","Service shop, fuel canopy and pumps",root,m);
            }

            private void BusShelter(Transform root)
            {
                var m=new Phase01SceneryMesh();
                m.Box(Concrete,0,.12f,0,5.80f,.29f,3.23f);
                m.Box(Roof,0,3.02f,0,5.48f,.21f,2.99f);
                m.Box(DeepGlass,0,1.93f,1.14f,4.66f,1.55f,.16f);
                m.Box(Glass,2.35f,1.91f,.41f,.14f,1.56f,1.44f);
                foreach(var x in new[]{-2.43f,0,2.43f})
                    m.Box(Steel,x,1.58f,1.13f,.16f,2.90f,.16f);
                m.Box(Steel,2.39f,1.58f,-1.14f,.16f,2.90f,.16f);
                m.Box(Equipment,-.20f,.75f,.63f,3.53f,.17f,.49f);
                foreach(var x in new[]{-1.6f,1.20f}) m.Box(Steel,x,.48f,.63f,.16f,.56f,.32f);
                m.Box(Steel,-3.29f,1.43f,-.94f,.13f,2.86f,.13f);
                m.Box(Blue,-3.29f,2.62f,-.94f,.57f,.66f,.20f);
                Model("RoadsideBusShelter","Road shelter, seat and stop sign",root,m);
            }

            private void CivilVehicle(Transform root,string name,Material body)
            {
                var m=new Phase01SceneryMesh();
                var hatch=name=="CivilHatchback";
                var flatbed=name=="CivilFlatbed";
                var half=hatch ? 1f : 1.17f;
                var front=hatch ? 2.15f : (flatbed ? 3.40f : 2.77f);
                var back=hatch ? -2.02f : (flatbed ? -3.48f : -2.51f);
                m.Box(flatbed ? Steel : body,0,.79f,(front+back)*.5f,half*2,flatbed ? .58f : 1.08f,front-back);
                if(flatbed)
                {
                    m.Box(body,0,1.11f,2.38f,2.34f,.86f,2.05f);
                    m.Box(Equipment,0,1.17f,-1.62f,2.40f,.25f,3.83f);
                    foreach(var side in new[]{-1,1})
                        m.Box(Concrete,side*1.17f,1.52f,-1.60f,.10f,.45f,3.84f);
                    m.Box(Concrete,0,1.53f,back,.2f+2.18f,.43f,.10f);
                    m.Box(Equipment,-.36f,1.71f,-.53f,1.35f,.83f,1.15f);
                    m.Box(Shade,.29f,1.55f,-2.14f,1.22f,.52f,1.36f);
                }
                m.Box(Dark,0,.50f,front,.86f, .22f,.13f);
                m.Box(Rubber,0,.54f,back,half*1.98f,.26f,.13f);
                var belt=hatch ? 1.28f : 1.42f;
                var top=hatch ? 1.97f : 2.63f;
                var tail=hatch ? -1.32f : (flatbed ? .47f : -2.47f);
                var wind=hatch ? .97f : (flatbed ? 2.41f : 1.55f);
                m.Section(body,body,new[] {XY(-half,belt),XY(half,belt),XY(half*.78f,top),XY(-half*.78f,top)},tail,wind);
                m.Box(DeepGlass,0,(top+belt)*.5f,wind+.012f,half*1.53f,(top-belt)*.67f,.11f);
                m.Box(Glass,-half*.30f,(top+belt)*.5f,wind+.081f,half*.61f,(top-belt)*.52f,.045f);
                foreach(var side in new[] {-1,1})
                {
                    var cabSpan=hatch ? 1.54f : .91f;
                    m.Box(DeepGlass,new Vector3(side*half*.91f,(top+belt)*.5f,wind-cabSpan*.53f),
                        new Vector3(.065f,(top-belt)*.57f,cabSpan),Quaternion.Euler(0,0,side*11));
                    m.Box(Steel,side*half*.98f,belt+.04f,wind-.88f,.11f,.06f,.22f);
                    m.Box(White,side*half*.70f,1.13f,front+.027f,.44f,.19f,.085f);
                    m.Box(Red,side*half*.72f,1.10f,back-.032f,.30f,.21f,.09f);
                    Wheel(m,side,half*1.01f,front*.62f,.43f,.24f);
                    Wheel(m,side,half*1.01f,back*.66f,.43f,.24f);
                }
                if(!hatch && !flatbed)
                {
                    m.Box(Steel,0,1.74f,back-.037f,.08f,1.37f,.12f);
                    m.Box(Cream,0,1.28f,back-.096f,.65f,.18f,.06f);
                }
                Model(name,"Body, glazing and wheels",root,m);
            }
        }
    }
}
