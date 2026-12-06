using UnityEngine;
using static AirCombat.DC11Geometry;

namespace AirCombat
{
    internal static partial class DC11RefinedGeometry
    {
        private static void BuildIsland(DC11Geometry g)
        {
            const float x = 40f;
            var island = g.Add("Island",new Vector3(x,DeckY,23));
            var shoulder = new[]
            {
                P(33.1f,-34),P(43,-39),P(50.6f,-31),P(50.4f,45),
                P(44,61),P(36.8f,58),P(30.9f,43),P(30.9f,-17)
            };
            var ledge = Inset(shoulder,40,9,.93f,.96f);
            Solid(island,"Hull","Shoulder",shoulder,DeckY,ledge,25.25f);
            var lower = Octagon(x,21,17.1f,60,3.8f,8.35f);
            var tier = Inset(lower,x,21,.93f,.93f,-.5f,-.5f);
            Belt(island,"Rim",lower,25.22f,lower,26.22f);
            Solid(island,"Equipment","Shoulder",lower,26.22f,tier,32.15f);
            var control = Octagon(39.1f,25.2f,16.9f,37.5f,3.03f,5.75f);
            var belt = Inset(control,39.1f,25.2f,.96f,.99f,-.18f,.28f);
            var lowerGlass = Inset(control,39.1f,25.2f,.945f,.979f,-.32f,.45f);
            var upperGlass = Inset(control,39.1f,25.2f,.889f,.949f,-.48f,1.25f);
            var eaves = Inset(upperGlass,38.6f,26.6f,1.118f,1.093f);
            var roof = Inset(eaves,38.6f,26.6f,.915f,.929f);
            Belt(island,"Hull",control,32.10f,belt,36.73f);
            Belt(island,"Rim",belt,36.73f,lowerGlass,38.26f);
            BuildGlazing(island,lowerGlass,upperGlass);
            Belt(island,"Vent",upperGlass,43.32f,eaves,44.01f);
            Solid(island,"Gunwale","Equipment",eaves,44.01f,roof,45.10f);
            var bridgeWing = Octagon(30.65f,34.1f,4.4f,11.8f,.86f,2.1f);
            var wingRoot = Inset(bridgeWing,30.65f,34.1f,.66f,.83f,1.75f,-.5f);
            var wingCap = Inset(bridgeWing,30.65f,34.1f,.94f,.95f);
            Belt(island,"Hull",wingRoot,35.18f,bridgeWing,37.18f);
            Solid(island,"Rim","PaintedSteel",bridgeWing,37.18f,wingCap,37.68f);
            Line(island,"Ivory",37.714f,P(29.16f,30.25f),P(29.16f,37.72f),.29f);
            var roofLid = Octagon(37.4f,34.8f,5.2f,7.8f,1.01f,1.49f);
            Solid(island,"Shoulder","PaintedSteel",roofLid,45.09f,Inset(roofLid,37.4f,34.8f,.9f,.89f),45.76f);
            Grille(island,40.5f,14.2f,45.09f,5.15f,8.4f,4);

            var tower = Octagon(39.5f,23.1f,9.3f,10.45f,1.97f,2.1f);
            var throat = Inset(tower,39.5f,23.1f,.57f,.62f,.35f,-1.7f);
            var crown = Inset(throat,39.85f,21.4f,.79f,.84f);
            Belt(island,"Hull",tower,45.09f,throat,53.79f);
            Solid(island,"Rim","PaintedSteel",throat,53.79f,crown,54.89f);
            var scanner = Octagon(39.45f,21.3f,13.8f,3.75f,.91f,.92f);
            Solid(island,"Rim","PaintedSteel",scanner,54.84f,Inset(scanner,39.45f,21.3f,.93f,.88f),57.02f);
            FacePanel(island,"Recess",Vector3.forward,new Vector3(39.45f,55.55f,23.13f),Vector3.right,10.6f,.58f);
            FacePanel(island,"GlassLight",Vector3.forward,new Vector3(39.45f,55.56f,23.2f),Vector3.right,9.15f,.29f);
            Box(island,"PaintedSteel",39.05f,55.3f,18.16f,.66f,7.04f,.78f);
            Box(island,"Faction",39.05f,62.12f,18.16f,.87f,.49f,.95f);
            Box(island,"Rim",41.7f,53.25f,22.0f,9.22f,.36f,.59f);
            Box(island,"GlassLight",45.9f,53.43f,22.0f,1.14f,.38f,1.02f);
            Box(island,"PaintedSteel",36.5f,45.09f,30.05f,.52f,5.14f,.4f);

            var aft = Octagon(41.8f,-11.2f,10.85f,23.8f,2.06f,4.7f);
            var service = Inset(aft,41.8f,-11.2f,.82f,.9f);
            Solid(island,"Hull","Equipment",aft,25.24f,service,32.76f);
            Grille(island,41.8f,-13,32.75f,5.83f,11.3f,5);
            var head = Octagon(41.8f,-6.8f,5.24f,6.42f,1.15f,1.58f);
            var neck = Inset(head,41.8f,-6.8f,.82f,.82f);
            Solid(island,"Rim","PaintedSteel",head,32.74f,neck,35.88f);
            g.Socket("BridgeVisual",new Vector3(38.8f,41.4f,35.3f));
        }

        private static void BuildGlazing(Part part,Vector2[] baseRing,Vector2[] roofRing)
        {
            Belt(part,"Glass",baseRing,38.26f,roofRing,43.32f);
            for (int face=0; face<baseRing.Length; face++)
            {
                int next = (face+1)%baseRing.Length;
                var axis = (baseRing[next]-baseRing[face]).normalized;
                var normal = P(axis.y,-axis.x);
                var outset = normal*.055f;
                int panels = face==2 || face==6 ? 6 : face==0 || face==4 ? 3 : 1;
                for (int panel=0; panel<panels; panel++)
                {
                    float start = (panel+.1f)/panels;
                    float end = (panel+.9f)/panels;
                    string paint = (face+panel)%3 == 0 ? "GlassLight" : "Glass";
                    part.Polygon(paint,V(normal,0),
                        V(Vector2.Lerp(baseRing[face],baseRing[next],start)+outset,38.25f),
                        V(Vector2.Lerp(baseRing[face],baseRing[next],end)+outset,38.25f),
                        V(Vector2.Lerp(roofRing[face],roofRing[next],end)+outset,43.31f),
                        V(Vector2.Lerp(roofRing[face],roofRing[next],start)+outset,43.31f));
                    if (panel==panels-1) continue;
                    float seam = (panel+1f)/panels;
                    float half = Mathf.Min(.035f,.44f/Vector2.Distance(baseRing[face],baseRing[next]));
                    part.Polygon("Vent",V(normal,0),
                        V(Vector2.Lerp(baseRing[face],baseRing[next],seam-half)+outset*1.6f,38.255f),
                        V(Vector2.Lerp(baseRing[face],baseRing[next],seam+half)+outset*1.6f,38.255f),
                        V(Vector2.Lerp(roofRing[face],roofRing[next],seam+half)+outset*1.6f,43.315f),
                        V(Vector2.Lerp(roofRing[face],roofRing[next],seam-half)+outset*1.6f,43.315f));
                }
            }
        }

        private static void BuildGalleries(DC11Geometry g)
        {
            var port = g.Add("Gallery_Port");
            var skirt = new[]
            {
                P(-47,-58),P(-37,-55),P(-32.8f,-42),P(-32.8f,49),
                P(-36.4f,61),P(-45.2f,56),P(-50.3f,34),P(-50.3f,-36)
            };
            var shoulder = Inset(skirt,-43,4,.93f,.96f);
            Solid(port,"Hull","Shoulder",skirt,DeckY,shoulder,23.44f);
            var service = Octagon(-41.55f,0,15.5f,99,3.1f,8.1f);
            Belt(port,"Equipment",service,23.41f,service,26.12f);
            var cover = Inset(service,-41.55f,0,.91f,.96f);
            Solid(port,"Shoulder","DeckMid",service,26.12f,cover,26.92f);
            foreach (float z in new[] {-33.2f,-11.1f,11.1f,33.2f})
            {
                FacePanel(port,"Recess",Vector3.right,new Vector3(-33.754f,24.83f,z),Vector3.forward,9.6f,2.45f);
                FacePanel(port,"PaintedSteel",Vector3.right,new Vector3(-33.71f,24.82f,z),Vector3.forward,8.6f,1.91f);
                FacePanel(port,"Vent",Vector3.right,new Vector3(-33.66f,24.8f,z),Vector3.forward,.23f,1.65f);
                FacePanel(port,"Ivory",Vector3.right,new Vector3(-33.61f,24.41f,z-1.6f),Vector3.forward,.48f,.22f);
                Line(port,"Amber",23.468f,P(-34.8f,z-3.1f),P(-34.8f,z+3.1f),.34f);
            }
            foreach (float z in new[] {-32.95f,11.25f})
                Grille(port,-42.25f,z,26.91f,9.15f,18.55f,7);
            foreach (float z in new[] {-10.95f,33.5f})
                AccessPanel(port,-42.25f,z,26.91f,8.35f,15.3f,"Equipment");
            foreach (float z in new[] {-43.1f,0f,43.1f})
                Number(port,"Ivory",26.954f,-43.05f,z,.92f,z==0f ? 12 : 13);

            var starboard = g.Add("Gallery_Starboard");
            var aftBlend = Octagon(41.35f,-45,15.6f,31,3.45f,7.56f);
            var aftTop = Inset(aftBlend,41.35f,-45,.89f,.90f);
            Solid(starboard,"Hull","Shoulder",aftBlend,DeckY,aftTop,24.78f);
            Grille(starboard,41.35f,-49.1f,24.77f,9.6f,15.6f,6);
            var foreBlend = Octagon(41.5f,54.8f,13.2f,20.7f,3.15f,5.1f);
            var foreTop = Inset(foreBlend,41.5f,54.8f,.88f,.88f);
            Solid(starboard,"Hull","Equipment",foreBlend,DeckY,foreTop,23.98f);
            Grille(starboard,41.5f,57.4f,23.97f,5.55f,7.5f,4);
        }
    }
}
