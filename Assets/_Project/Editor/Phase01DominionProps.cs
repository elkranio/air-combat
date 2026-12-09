using UnityEditor;
using UnityEngine;

namespace AirCombat
{
    public static partial class Phase01FrontierAuthoring
    {
        [MenuItem("Air Combat/Authoring/Phase 01/Build Dominion field props")]
        public static void BuildDominionProps()
        {
            RequireEditScene();
            new Author("DominionFieldProps",null).DominionKit();
        }

        private sealed partial class Author
        {
            public void DominionKit()
            {
                var canvas=Tint("Dominion field canvas",Cream,new Color(.43f,.47f,.36f));
                var panel=Tint("Dominion equipment panels",Equipment,new Color(.38f,.43f,.38f));
                var signal=Tint("Dominion muted identification stripe",Red,new Color(.49f,.24f,.20f));
                var tent=SavePrefab("DominionFieldTent", t=>FieldTent(t,canvas,panel));
                var command=SavePrefab("DominionCommandModule", t=>CommandModule(t,panel,signal));
                var mast=SavePrefab("DominionSignalMast", SignalMast);
                var container=SavePrefab("DominionLogisticsContainer", t=>LogisticsContainer(t,panel,signal));
                SavePrefab("DominionFieldSite",root =>
                {
                    On(command,root,0,0,13,y:0);
                    On(tent,root,-12,5,346,y:0);
                    On(container,root,9,5,18,y:0);
                    On(mast,root,7,-2,-12,y:0);
                    Existing(FieldSites+"ENV04_D_Generator",root,6,0,-6,25);
                    Existing(FieldSites+"ENV04_B_SupplyCrate",root,-4,0,-5,13);
                    Existing(FieldSites+"ENV04_E_Pallet",root,3,0,-6,-10);
                });
            }

            private void CommandModule(Transform root,Material panel,Material signal)
            {
                var m=new Phase01SceneryMesh();
                foreach (var x in new[]{-3.63f,3.63f})
                    m.Box(Steel,x,.25f,0,.49f,.48f,6.45f);
                m.Section(panel,panel,new[]{XY(-4.05f,.52f),XY(4.05f,.52f),XY(4.05f,2.77f),XY(3.43f,3.45f),
                    XY(-3.43f,3.45f),XY(-4.05f,2.77f)},-2.67f,2.67f);
                foreach(float x in new[]{-3.82f,3.82f})
                {
                    m.Box(Steel,x,1.52f,-2.73f,.22f,2.15f,.14f);
                    m.Box(Steel,x,1.52f,2.73f,.22f,2.15f,.14f);
                }
                m.Box(signal,0,2.97f,-2.72f,6.78f,.21f,.14f);
                Window(m,-1.7f,2.26f,-2.76f,2.45f,.68f);
                m.Box(Dark,2.23f,1.58f,-2.78f,1.39f,2.06f,.19f);
                m.Box(Steel,2.23f,.16f,-3.69f,1.84f,.30f,.75f);
                m.Box(Steel,2.23f,.34f,-3.19f,1.84f,.28f,.61f);
                m.Box(Shade,1.88f,3.60f,.62f,2.43f,.32f,2.18f);
                m.Box(Steel,1.88f,3.81f,.62f,1.82f,.16f,1.65f);
                for(int n=0;n<6;n++) m.Box(panel,1.28f+n*.24f,3.92f,.62f,.09f,.10f,1.45f);
                m.Tube(Steel,new Vector3(-2.87f,3.44f,1.45f),new Vector3(-2.87f,6.04f,1.45f),.076f,.04f,6);
                Model("DominionCommandModule","Skidded operations cabin and roof equipment",root,m);
            }

            private void FieldTent(Transform root,Material canvas,Material trim)
            {
                var m=new Phase01SceneryMesh();
                var outline=new[]{XY(-3.47f,.03f),XY(3.47f,.03f),XY(3.01f,2.12f),XY(1.95f,3.36f),
                    XY(0,3.99f),XY(-1.95f,3.36f),XY(-3.01f,2.12f)};
                m.Section(canvas,trim,outline,-4.32f,4.32f);
                foreach(float x in new[]{-1.6f,1.6f})
                    m.Box(canvas,x,.96f,-4.40f,1.19f,1.87f,.21f);
                m.Box(Dark,0,.94f,-4.41f,1.86f,1.88f,.16f);
                m.Box(trim,0,2.02f,-4.52f,2.18f,.31f,.29f);
                foreach(int side in new[]{-1,1})
                {
                    m.Box(trim,side*3.2f,.27f,0,.31f,.46f,8.82f);
                    foreach(var z in new[]{-3.8f,-1.25f,1.25f,3.8f})
                    {
                        m.Beam(trim,new Vector3(side*3.36f,.33f,z),new Vector3(side*3.02f,2.12f,z),.14f,.14f);
                        m.Beam(Steel,new Vector3(side*3.02f,2.11f,z),new Vector3(side*4.12f,.09f,z),.046f,.046f);
                        m.Box(Steel,side*4.12f,.10f,z,.14f,.22f,.13f);
                    }
                }
                Model("DominionFieldTent","Ribbed shelter and guy lines",root,m);
            }

            private void SignalMast(Transform root)
            {
                var m=new Phase01SceneryMesh();
                m.Box(Concrete,0,.14f,0,2.45f,.29f,2.45f);
                m.Box(Equipment,.71f,.89f,0,.94f,1.63f,1.39f);
                Lattice(m,1.65f,.38f,8.3f,5);
                m.Tube(Steel,new Vector3(0,8.25f,0),new Vector3(0,10.15f,0),.09f,.067f,8);
                m.Beam(Steel,new Vector3(-1.68f,8.86f,0),new Vector3(1.68f,8.86f,0),.089f,.089f);
                foreach(var x in new[]{-1.43f,-.59f,.48f,1.26f})
                    m.Beam(Cream,new Vector3(x,8.86f,-.65f),new Vector3(x,8.86f,.65f),.055f,.079f);
                m.Box(Shade,-.80f,7.53f,.12f,.61f,1.36f,.26f);
                m.Box(Shade,.72f,7.56f,.12f,.66f,1.28f,.26f);
                Model("DominionSignalMast","Mast, relay boxes and aerials",root,m);
            }

            private void LogisticsContainer(Transform root,Material body,Material signal)
            {
                var m=new Phase01SceneryMesh();
                m.Box(body,0,1.47f,0,2.45f,2.83f,6.5f);
                m.Box(Steel,0,.16f,0,2.60f,.32f,6.66f);
                m.Box(body,0,2.89f,0,2.57f,.20f,6.63f);
                foreach (int side in new[]{-1,1})
                {
                    for (int i=0;i<11;i++)
                        m.Box(Shade,side*1.25f,1.49f,-2.83f+.566f*i,.098f,2.38f,.14f);
                    m.Box(Steel,side*1.2f,1.50f,3.28f,.19f,2.66f,.17f);
                    m.Box(Dark,side*.584f,1.49f,-3.27f,1.04f,2.42f,.11f);
                    m.Box(body,side*.584f,1.49f,-3.36f,.94f,2.29f,.08f);
                    m.Box(Steel,side*.45f,1.50f,-3.43f,.067f,2.26f,.084f);
                }
                m.Box(signal,0,2.96f,-1.84f,1.33f,.081f,1.43f);
                Model("DominionLogisticsContainer","Corrugated shell and locking doors",root,m);
            }
        }
    }
}
