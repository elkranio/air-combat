using UnityEngine;

namespace AirCombat
{
    public static partial class Phase01FrontierAuthoring
    {
        private sealed partial class Author
        {
            private void Gable(Phase01SceneryMesh m,Material roof,Material end,float width,float depth,
                float eave,float peak,float cx=0,float cz=0)
            {
                var half=width*.5f;
                m.Section(end,end,new[]{XY(cx-half,eave-.27f),XY(cx+half,eave-.27f),XY(cx,peak-.23f)},
                    cz-depth*.5f+.31f,cz+depth*.5f-.31f);
                foreach (var side in new[]{-1,1})
                {
                    var a=new Vector3(cx,eave+(peak-eave),cz);
                    var b=new Vector3(cx+half*side,eave,cz);
                    var center=(a+b)*.5f;
                    var angle=side*Mathf.Atan2(eave-peak,half)*Mathf.Rad2Deg;
                    m.Box(roof,center,new Vector3(Vector3.Distance(a,b)+.16f,.24f,depth),Quaternion.Euler(0,0,angle));
                    m.Box(Steel,b.x,b.y-.13f,b.z,.15f,.14f,depth+.06f);
                }
                m.Box(roof,cx,peak+.07f,cz,.27f,.16f,depth+.08f);
            }

            private void Dwelling(Transform root,string name,float w,float d,float h,Material roof,bool twoFloors)
            {
                var m=new Phase01SceneryMesh();
                m.Box(Concrete,0,.14f,0,w+.55f,.42f,d+.42f);
                m.Box(Cream,0,h*.5f,0,w,h,d);
                m.Box(Shade,0,.45f,-d*.5f-.03f,w+.12f,.52f,.14f);
                m.Box(Shade,0,.46f,d*.5f+.03f,w+.12f,.55f,.15f);
                Gable(m,roof,Cream,w+1.24f,d+1.45f,h+.19f,h+2.55f);
                var chimneyX=w*.24f;
                m.Box(Equipment,chimneyX,h+1.88f,.95f,.87f,2.4f,1.05f);
                m.Box(Shade,chimneyX,h+3.09f,.95f,1.08f,.22f,1.26f);
                m.Box(Dark,chimneyX,h+3.22f,.95f,.54f,.08f,.60f);
                var facade=-d*.5f;
                float doorX=w*.18f;
                m.Box(Dark,doorX,1.44f,facade-.075f,1.6f,2.6f,.22f);
                m.Box(Shade,doorX,.17f,facade-.80f,2.3f,.35f,1.53f);
                m.Box(roof,doorX,2.99f,facade-1.0f,2.8f,.23f,2.18f);
                foreach (var dx in new[]{-.99f,.99f})
                    m.Box(Equipment,doorX+dx,1.55f,facade-1.78f,.15f,2.91f,.16f);
                Window(m,-w*.31f,2.05f,facade-.08f,w*.21f,1.27f);
                Window(m,-w*.05f,2.05f,facade-.08f,w*.16f,1.27f);
                Window(m,-w*.22f,2.01f,-facade+.08f,w*.27f,1.27f);
                Window(m,w*.21f,2.01f,-facade+.08f,w*.27f,1.27f);
                foreach (var x in new[]{-w*.31f,w*.31f})
                {
                    var face=twoFloors ? 4.65f : h+.61f;
                    Window(m,twoFloors ? x : x*.61f,face,facade-.09f,twoFloors ? 1.65f : .91f,.79f);
                }
                foreach (var sign in new[]{-1,1})
                    m.Box(DeepGlass,sign*(w*.5f+.07f),2.02f,.75f,.15f,1.05f,d*.23f);
                if(w>12f)
                {
                    m.Box(Shade,-w*.5f-1.2f,1.32f,.92f,2.6f,2.64f,4.2f);
                    m.Box(roof,-w*.5f-1.23f,2.72f,.92f,2.85f,.25f,4.48f);
                }
                Model(name,"Foundations, roof and joinery",root,m);
            }

            private void Barn(Transform root,Material roof,Material siding)
            {
                var m=new Phase01SceneryMesh();
                m.Box(Concrete,0,.14f,0,16.3f,.36f,13.4f);
                var outline=new[]{XY(-7.65f,.3f),XY(7.65f,.3f),XY(7.65f,5.25f),XY(4.6f,8.35f),
                    XY(0,10.17f),XY(-4.6f,8.35f),XY(-7.65f,5.25f)};
                m.Section(siding,siding,outline,-6.2f,6.2f);
                foreach (var sign in new[]{-1,1})
                {
                    var edge=new Vector2(sign*8.01f,5.05f);
                    var knee=new Vector2(sign*4.74f,8.61f);
                    var peak=new Vector2(0,10.45f);
                    RoofSlope(edge,knee); RoofSlope(knee,peak);
                    for (int i=0;i<5;i++)
                    {
                        float z=-4.85f+i*2.35f;
                        m.Box(Equipment,sign*7.68f,2.98f,z,.13f,4.69f,.12f);
                    }
                    m.Box(Cream,sign*7.72f,4.15f,-3.0f,.12f,.75f,1.91f);
                    m.Box(Dark,sign*7.8f,4.15f,-3.0f,.10f,.51f,1.65f);
                }
                m.Box(Equipment,0,2.58f,-6.25f,6.30f,4.58f,.26f);
                m.Box(Dark,0,2.59f,-6.43f,5.64f,4.03f,.20f);
                m.Box(Cream,0,4.72f,-6.55f,5.95f,.19f,.17f);
                foreach (var sign in new[]{-1,1})
                {
                    m.Box(siding,sign*2.20f,2.59f,-6.55f,1.16f,3.98f,.15f);
                    m.Beam(Equipment,new Vector3(sign*2.71f,1,-6.66f),new Vector3(sign*1.65f,4.2f,-6.66f),.13f,.13f);
                }
                Window(m,0,6.87f,-6.29f,2.2f,1.37f);
                m.Box(Shade,0,.15f,-7.07f,6.3f,.30f,2.2f);
                Model("GambrelBarn","Board siding, gambrel roof and sliding doors",root,m);

                void RoofSlope(Vector2 a,Vector2 b)
                {
                    var center=(a+b)*.5f;
                    var angle=Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg;
                    m.Box(roof,new Vector3(center.x,center.y,0),new Vector3(Vector2.Distance(a,b)+.22f,.23f,13.75f),
                        Quaternion.Euler(0,0,angle));
                }
            }

            private void Greenhouse(Transform root)
            {
                var m=new Phase01SceneryMesh();
                m.Box(Concrete,0,.12f,0,8.85f,.30f,12.05f);
                var greenGlass=Tint("Greenhouse glazing",Glass,new Color(.42f,.62f,.57f));
                var paleGlass=Tint("Greenhouse high glass",Glass,new Color(.55f,.69f,.64f));
                var outline=new[]{XY(-4,.27f),XY(4,.27f),XY(4,2.65f),XY(2.9f,4.02f),XY(0,4.73f),XY(-2.9f,4.02f),XY(-4,2.65f)};
                m.Section(greenGlass,paleGlass,outline,-5.7f,5.7f);
                for(int i=0;i<6;i++)
                {
                    float z=-5.75f+i*2.30f;
                    for(int j=1;j<outline.Length;j++)
                    {
                        var a=outline[j]; var b=outline[(j+1)%outline.Length];
                        m.Beam(Cream,new Vector3(a.x,a.y,z),new Vector3(b.x,b.y,z),.115f,.115f);
                    }
                }
                foreach(var p in outline)
                    m.Beam(Cream,new Vector3(p.x,p.y,-5.77f),new Vector3(p.x,p.y,5.77f),.13f,.13f);
                m.Box(DeepGlass,0,1.61f,-5.78f,1.71f,2.48f,.14f);
                m.Box(Cream,0,2.93f,-5.85f,1.92f,.12f,.14f);
                Model("MarketGreenhouse","Glazing, mullions and greenhouse door",root,m);
            }

            private void Silo(Transform root)
            {
                var m=new Phase01SceneryMesh();
                Vector3 Y(float y)=>new Vector3(0,y,0);
                m.Tube(Concrete,Y(0),Y(.34f),2.64f,2.64f,12);
                m.Tube(Shade,Y(.34f),Y(.82f),2.30f,2.30f,12);
                m.Tube(LightConcrete,Y(.82f),Y(6.7f),2.25f,2.25f,12);
                for (int i=0;i<7;i++)
                    m.Tube(Concrete,Y(.92f+i*.91f),Y(1.02f+i*.91f),2.29f,2.29f,12);
                m.Tube(Roof,Y(6.72f),Y(8.20f),2.33f,.34f,12);
                m.Tube(LightRoof,Y(8.18f),Y(8.47f),.36f,.25f,10);
                foreach(var x in new[]{-.36f,.36f})
                    m.Beam(Steel,new Vector3(x,.3f,-2.36f),new Vector3(x,7.40f,-2.36f),.075f,.075f);
                for(var y=.6f;y<=7.2f;y+=.37f)
                    m.Beam(Steel,new Vector3(-.36f,y,-2.36f),new Vector3(.36f,y,-2.36f),.062f,.062f);
                Model("GrainSilo","Ribbed silo and ladder",root,m);
            }

            private void Tractor(Transform root,Material body)
            {
                var m=new Phase01SceneryMesh();
                m.Box(Steel,0,.89f,0,1.72f,.35f,4.2f);
                m.Box(body,0,1.48f,1.05f,1.55f,.82f,2.43f);
                m.Box(Dark,0,1.46f,2.30f,1.16f,.59f,.14f);
                m.Box(DeepGlass,0,2.20f,-.79f,1.66f,1.71f,1.76f);
                m.Box(body,0,3.14f,-.78f,1.92f,.22f,2.04f);
                foreach (var s in new[]{-1,1})
                {
                    m.Box(Steel,s*.84f,2.38f,.06f,.11f,1.44f,.13f);
                    m.Box(LightRoof,s*.86f,2.60f,-.72f,.05f,.52f,1.34f);
                    m.Box(body,s*1.13f,1.92f,-1.34f,.93f,.25f,1.54f);
                    Wheel(m,s,1.13f,-1.27f,.98f,.53f);
                    Wheel(m,s,1.03f,1.55f,.53f,.37f);
                }
                m.Tube(Steel,new Vector3(.56f,1.72f,1.30f),new Vector3(.56f,2.77f,1.30f),.105f,.09f,8);
                m.Box(Equipment,0,.78f,-2.22f,.91f,.26f,.39f);
                Model("FarmTractor","Tractor, cab and field tyres",root,m);
            }

            private void Wheel(Phase01SceneryMesh m,int side,float x,float z,float radius,float width)
            {
                var center=new Vector3(x*side,radius,z);
                var axis=Vector3.right*side;
                m.Tube(Rubber,center-axis*width*.5f,center+axis*width*.5f,radius,radius*.98f,12);
                m.Tube(Shade,center+axis*width*.51f,center+axis*width*.58f,radius*.57f,radius*.51f,10);
            }

            private void Windpump(Transform root)
            {
                var m=new Phase01SceneryMesh();
                Lattice(m,2.8f,.72f,8.2f,5);
                m.Box(Steel,0,8.25f,0,1.15f,.55f,1.4f);
                m.Beam(Steel,new Vector3(0,8.32f,.45f),new Vector3(0,8.88f,2.92f),.18f,.18f);
                m.Box(Roof,0,9.0f,2.64f,.18f,1.02f,1.3f);
                Model("WindpumpTower","Lattice tower and tail vane",root,m);
                var wheel=new Phase01SceneryMesh();
                wheel.Tube(Equipment,Vector3.zero,Vector3.forward*.32f,.30f,.24f,10);
                for(int i=0;i<12;i++)
                {
                    var q=Quaternion.Euler(0,0,i*30);
                    var n=Quaternion.Euler(0,0,(i+1)*30);
                    wheel.Beam(Steel,q*new Vector3(0,2.51f,.12f),n*new Vector3(0,2.51f,.12f),.06f,.075f);
                    wheel.Box(LightConcrete,q*new Vector3(.17f,1.76f,.06f),new Vector3(.37f,1.41f,.13f),q*Quaternion.Euler(0,18,12));
                }
                var rotor=Model("WindpumpWheel","Multi-blade wheel",root,wheel,new Vector3(0,8.28f,-.81f));
                rotor.gameObject.AddComponent<SceneryMotion>().Configure(SceneryMotion.Motion.Rotate,Vector3.forward,89);
            }

            private void Lattice(Phase01SceneryMesh m,float width,float tip,float height,int sections)
            {
                Vector3 Point(int i,int level)
                {
                    var half=Mathf.Lerp(width,tip,(float)level/sections)*.5f;
                    return new Vector3((i==0||i==3 ? -1:1)*half,height*level/sections,(i<2 ? -1:1)*half);
                }
                for (int i=0;i<4;i++)
                {
                    var p=Point(i,0); var next=(i+1)%4;
                    m.Box(Concrete,p.x,.15f,p.z,.8f,.35f,.80f);
                    m.Beam(Steel,p,Point(i,sections),.16f,.16f);
                    for(int level=1;level<=sections;level++)
                    {
                        m.Beam(Steel,Point(i,level),Point(next,level),.09f,.09f);
                        m.Beam(Steel,Point(i,level-1),Point(next,level),.075f,.075f);
                    }
                }
            }
        }
    }
}
