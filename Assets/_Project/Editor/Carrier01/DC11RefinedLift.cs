using UnityEngine;
using static AirCombat.DC11Geometry;

namespace AirCombat
{
    internal static partial class DC11RefinedGeometry
    {
        private const float HangarHalfPortal = 25.5f, HangarBottom = 13.92f, HangarTop = 20.65f;

        // The targeted authoring pass and a future full A2 bake share the same source.
        internal static DC11Geometry BuildLiftForHangar()
        {
            var g = new DC11Geometry();
            BuildLift(g);
            return g;
        }

        private static void BuildLift(DC11Geometry g)
        {
            var shaft = g.Add("Lift_Well");
            var deckOpening = Rectangle(WellHalfWidth,WellHalfLength);
            var liner = Rectangle(27.1f,39.1f);
            var heel = Rectangle(27.15f,39.15f);
            WellWalls(shaft,"Rim",deckOpening,DeckY,liner,20.7f);
            WellWalls(shaft,"Well",liner,20.7f,heel,10.8f, true);
            WellWalls(shaft,"Vent",heel,10.8f,Rectangle(26.65f,38.65f),8.65f);
            Flat(shaft,"Recess",8.65f,Rectangle(26.65f,38.65f));
            for (int side=-1; side<=1; side+=2)
            {
                var inward = -side*Vector3.right;
                foreach (float z in new[] {-30f,-18f,-6f,6f,18f,30f})
                {
                    FacePanel(shaft,"Recess",inward,new Vector3(side*27.06f,15.87f,z),Vector3.forward,11.1f,8.65f);
                    FacePanel(shaft,"Equipment",inward,new Vector3(side*26.97f,16.0f,z),Vector3.forward,8.85f,6.6f);
                    FacePanel(shaft,"Vent",inward,new Vector3(side*26.91f,15.6f,z),Vector3.forward,6.95f,4.2f);
                    for (int rung=0; rung<3; rung++)
                        FacePanel(shaft,"Rim",inward,new Vector3(side*26.86f,14.45f+rung*1.1f,z),Vector3.forward,6.65f,.34f);
                    FacePanel(shaft,"Rim",inward,new Vector3(side*26.81f,18.96f,z),Vector3.forward,7.15f,1.15f);
                    FacePanel(shaft,"Lamp",inward,new Vector3(side*26.75f,18.96f,z),Vector3.forward,5.75f,.49f);
                }
                foreach (float z in new[] {-36f,-24f,-12f,0f,12f,24f,36f})
                    FacePanel(shaft,"Gunwale",inward,new Vector3(side*26.84f,15.7f,z),Vector3.forward,.84f,8.75f);
                // The aft panel bank would close the new internal taxi portal.
                if (side < 0) continue;
                foreach (float x in new[] {-19.1f,-6.4f,6.4f,19.1f})
                {
                    var end = -side*Vector3.forward;
                    FacePanel(shaft,"Equipment",end,new Vector3(x,16.2f,side*39.015f),Vector3.right,10.2f,6.5f);
                    FacePanel(shaft,"Recess",end,new Vector3(x,16.2f,side*38.95f),Vector3.right,8.7f,5.1f);
                    FacePanel(shaft,"Lamp",end,new Vector3(x,18.72f,side*38.87f),Vector3.right,5.6f,.49f);
                    FacePanel(shaft,"Rim",end,new Vector3(x,14.96f,side*38.86f),Vector3.right,7.6f,.39f);
                }
            }

            var collar = g.Add("Lift_Collar");
            for (int side=-1; side<=1; side+=2)
            {
                var baseSide = Octagon(side*28.62f,0,3.2f,78.0f,.88f,1.43f);
                var sideShroud = Inset(baseSide,side*28.62f,0,.84f,.99f);
                Solid(collar,"Rim","Shoulder",baseSide,DeckY,sideShroud,22.64f);
                Line(collar,"Recess",22.682f,P(side*28.45f,-37.4f),P(side*28.45f,37.4f),.88f);
                for (int i=0; i<10; i++)
                {
                    float z = -32.4f+i*7.2f;
                    string paint = i%3==1 ? "Lamp" : "Amber";
                    Line(collar,paint,22.719f,P(side*28.45f,z-1.6f),P(side*28.45f,z+1.6f),.46f);
                }

                var end = Octagon(0,side*40.68f,58.4f,3.15f,2.4f,.87f);
                Solid(collar,"Shoulder","Rim",end,DeckY,Inset(end,0,side*40.68f,.966f,.89f),22.59f);
                for (int i=0; i<16; i++)
                {
                    float x = -24f+i*3.2f;
                    Line(collar,i%4==0 ? "Ivory" : "Amber",22.636f,P(x,side*39.88f),P(x+1.05f,side*41.42f),.69f);
                }
                foreach (float x in new[] {-29.1f,29.1f})
                {
                    var pad = Octagon(x,side*40.58f,3.65f,4.95f,.65f,.98f);
                    Solid(collar,"Hull","Equipment",pad,22.1f,Inset(pad,x,side*40.58f,.8f,.86f),23.31f);
                    Box(collar,"Lamp",x,23.30f,side*40.58f,.82f,.16f,1.56f);
                }
            }

            var platform = g.Add("GroupLift",new Vector3(0,DeckY,0));
            var outline = Octagon(0,0,51.25f,75.2f,2.35f,2.4f);
            var lower = Inset(outline,0,0,.968f,.974f);
            var apron = Inset(outline,0,0,.967f,.978f);
            Belt(platform,"Rim",lower,19.75f,outline,20.86f);
            Belt(platform,"PaintedSteel",outline,20.86f,outline,21.28f);
            Belt(platform,"Rim",outline,21.28f,apron,DeckY);
            Flat(platform,"Platform",DeckY,apron);
            Outline(platform,"Well",22.029f,apron,Inset(apron,0,0,.928f,.952f));
            Outline(platform,"Amber",22.065f,Inset(apron,0,0,.973f,.976f),Inset(apron,0,0,.945f,.962f));
            foreach (float x in new[] {-8f,8f})
                Line(platform,"Vent",22.042f,P(x,-33),P(x,33),.47f);
            foreach (float z in new[] {-4.15f,4.15f})
                Line(platform,"Vent",22.057f,P(-22.2f,z),P(22.2f,z),.56f);
            Line(platform,"Ivory",22.069f,P(-4.2f,1.05f),P(-4.2f,-1.7f),.31f);
            Line(platform,"Ivory",22.069f,P(-4.03f,-1.73f),P(-2.51f,-1.73f),.31f);
            Number(platform,"Ivory",22.069f,-1.31f,-1.92f,1.46f,1);
            for (int i=0; i<6; i++)
            {
                float x=(i%3 - 1)*15.7f;
                float z=i<3 ? -18f : 18f;
                ParkingPosition(platform,x,z,i+1);
                g.Socket($"VTOL_{i+1:00}",new Vector3(x,0,z),"GroupLift");
            }
            g.Socket("LiftLower",new Vector3(0,14f,0));
            BuildHangar(g);
        }

        private static void BuildHangar(DC11Geometry g)
        {
            // Fixed floor stops just aft of the platform outer edge Z=-37.6.
            // The .06u seat clearance is deliberate; no fixed geometry enters the sweep.
            var interior = g.Add("HangarInterior");
            Box(interior,"DeckAft",0,13.30f,-76.325f,52f,.64f,77.35f);
            foreach (int side in new[] {-1,1})
            {
                Box(interior,"Well",side*26f,13.94f,-77.1f,1f,6.71f,75.8f);
                Line(interior,"Vent",13.967f,P(side*7.85f,-114),P(side*7.85f,-39.4f),.34f);
                Line(interior,"Amber",13.969f,P(side*24.4f,-114),P(side*24.4f,-39.4f),.48f);
            }
            Box(interior,"Recess",0,13.94f,-115.35f,52f,6.71f,.7f);
            // Separate ceiling lets only the sandbox cutaway hide it.
            var roof = g.Add("HangarCeiling");
            Box(roof,"Recess",0,HangarTop,-77.1f,52f,.35f,75.8f);
            roof.Polygon("Recess",Vector3.down,new Vector3(-26f,HangarTop,-115f),
                new Vector3(26f,HangarTop,-115f),new Vector3(26f,HangarTop,-39.2f),new Vector3(-26f,HangarTop,-39.2f));
            for (int i=0;i<6;i++)
                g.Socket($"HangarSpawn_{i+1:00}",new Vector3((i%3-1)*15.7f,14f,i<3 ? -100f : -70f),"HangarInterior");
            g.Socket("HangarEntrance",new Vector3(0,14f,-39.1f),"HangarInterior");
        }

        private static void ParkingPosition(Part platform,float x,float z,int id)
        {
            var pad = Octagon(x,z,13.4f,21.8f,1.08f,1.42f);
            Flat(platform,"Bay",22.021f,pad);
            Outline(platform,"PaintedSteel",22.051f,pad,Inset(pad,x,z,.93f,.953f));
            foreach (int side in new[] {-1,1})
            {
                foreach (int end in new[] {-1,1})
                {
                    var start = P(x + side*5.96f,z + end*8.15f);
                    Line(platform,"Ivory",22.074f,start,start+P(0,-end*2.7f),.46f);
                    var elbow = start+P(0,end*.55f);
                    Line(platform,"Ivory",22.074f,elbow,elbow+P(-side*3.4f,0),.46f);
                }
                Line(platform,"PaintedSteel",22.058f,P(x+side*5.1f,z-2.25f),P(x+side*5.1f,z+2.25f),.28f);
            }
            Number(platform,"Ivory",22.078f,x-1.91f,z-12.47f,1.17f,id);
        }

        private static Vector2[] Rectangle(float halfWidth,float halfLength) => new[]
        {
            P(-halfWidth,-halfLength), P(halfWidth,-halfLength), P(halfWidth,halfLength), P(-halfWidth,halfLength)
        };

        private static void WellWalls(Part part,string paint,Vector2[] upper,float top,Vector2[] lower,float bottom,bool aftPortal=false)
        {
            for (int i=0; i<upper.Length; i++)
            {
                int next=(i+1)%upper.Length;
                Vector2 edge=upper[next]-upper[i];
                Vector3 normal=V(P(-edge.y,edge.x),0);
                if (aftPortal && i==0)
                {
                    // The rear rectangular well face slopes slightly in Z.
                    // Keep both jambs and the upper/lower bands on its exact plane.
                    Vector3 At(float x,float y) => new Vector3(x,y,Mathf.Lerp(lower[0].y,upper[0].y,Mathf.InverseLerp(bottom,top,y)));
                    float w=HangarHalfPortal;
                    part.Polygon(paint,normal,V(upper[0],top),At(-w,top),At(-w,bottom),V(lower[0],bottom));
                    part.Polygon(paint,normal,At(w,top),V(upper[1],top),V(lower[1],bottom),At(w,bottom));
                    part.Polygon(paint,normal,At(-w,HangarBottom),At(w,HangarBottom),At(w,bottom),At(-w,bottom));
                    part.Polygon(paint,normal,At(-w,top),At(w,top),At(w,HangarTop),At(-w,HangarTop));
                    continue;
                }
                part.Polygon(paint,normal,V(upper[i],top),V(upper[next],top),V(lower[next],bottom),V(lower[i],bottom));
            }
        }
    }
}
