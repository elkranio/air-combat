using System;
using UnityEngine;
using static AirCombat.DC11Geometry;

namespace AirCombat
{
    internal static partial class DC11RefinedGeometry
    {
        private static readonly Station[] Profile =
        {
            new(-149,-28,28), new(-146,-37,37), new(-141,-43,43), new(-134,-47,47),
            new(-123,-51.5f,51.5f), new(-100,-53.4f,53.4f), new(-65,-54.4f,54.4f), new(-39,-54.7f,54.7f),
            new(0,-55,55), new(39,-54.8f,54.8f), new(66,-53,53), new(83,-50,50),
            new(96,-46,46), new(111,-39.5f,39.5f), new(123,-30.8f,30.8f),
            new(135,-20,20), new(145,-9.6f,9.6f), new(151,-2.25f,2.25f)
        };

        private const float DeckMark = DeckY + .048f;

        internal static DC11Geometry Build(GameObject baseline)
        {
            var g = new DC11Geometry();
            Paint(g);
            g.Hull(Profile, new[]
            {
                new Level(-9,.38f,"Keel",12f,19f), new Level(-.7f,.68f,"Keel",6.4f,11.8f),
                new Level(1.7f,.699f,"Boot",4.4f,9.3f), new Level(5,.749f,"Boot",0f,5.6f),
                new Level(15.7f,.864f,"Hull"), new Level(17.4f,.906f,"Hull"),
                new Level(19.2f,.948f,"Shoulder"), new Level(20.3f,.993f,"Rim"),
                new Level(21.3f,1.014f,"Gunwale"), new Level(DeckY,1,"Shoulder")
            });
            g.Deck(Profile,"Deck","DeckAft","DeckMid","DeckMid");
            BuildLift(g);
            BuildIsland(g);
            BuildGalleries(g);
            BuildStern(g);
            BuildBow(g);
            BuildHullDetails(g);
            DeckMarkings(g);
            AddDefenseModules(g, baseline);
            return g;
        }

        private static void Paint(DC11Geometry g)
        {
            g.Color("Keel","172C39",.28f);
            g.Color("Boot","744941",.25f);
            g.Color("Hull","465F6C",.29f);
            g.Color("Shoulder","5D7582",.29f);
            g.Color("Gunwale","81979F",.31f);
            g.Color("Rim","364952",.24f);
            g.Color("Deck","4D5860",.16f);
            g.Color("DeckMid","455965",.16f);
            g.Color("DeckAft","43545F",.14f);
            g.Color("Equipment","627178",.24f);
            g.Color("PaintedSteel","77898C",.27f);
            g.Color("PaleSteel","A6ADAA",.31f);
            g.Color("Vent","303F47",.23f);
            g.Color("Recess","202C34",.16f);
            g.Color("Glass","224753",.71f,.2f);
            g.Color("GlassLight","396671",.69f,.2f);
            g.Color("Ivory","E0DEC6",.22f);
            g.Color("Amber","DBAE63",.24f);
            g.Color("Faction","B94D43",.24f);
            g.Color("Well","243640",.16f);
            g.Color("Lamp","8BCAC1",.29f);
            g.Color("Platform","6F8189",.2f);
            g.Color("Bay","425660",.16f);
        }

        private static void BuildStern(DC11Geometry g)
        {
            // C02a: one scenic deck module; only the dark insets animate.
            // All geometry remains exterior set dressing above the existing deck.
            var bank = g.Add("Cell_Bank", new Vector3(0,DeckY,-128));
            var footprint = Octagon(0,-128,58,33,8,7);
            var sill = Inset(footprint,0,-128,.91f,.92f);
            const float floor = 23.16f, rim = 25.15f;
            const float tileW = 13.8f, tileL = 11f;
            Vector2[] Tile(float x,float z,float w,float l) => new[]
            {
                P(x-w*.5f,z-l*.5f), P(x+w*.5f,z-l*.5f),
                P(x+w*.5f,z+l*.5f), P(x-w*.5f,z+l*.5f)
            };
            Belt(bank,"Hull",footprint,DeckY,sill,floor);
            Flat(bank,"Equipment",floor,sill);
            var block = Tile(0,-128,3*tileW,2*tileL);
            Belt(bank,"Rim",block,floor,block,rim);
            for (int id=1; id<=6; id++)
            {
                float x = ((id-1)%3 - 1) * tileW;
                float z = -128f + (id <= 3 ? -.5f : .5f) * tileL;
                var tile = Tile(x,z,tileW,tileL);
                var recess = Tile(x,z,tileW-1.6f,tileL-1.6f);
                // Adjacent light frames share their boundaries; no loose pads.
                Outline(bank,"PaleSteel",rim,tile,recess);
                WellWalls(bank,"Vent",recess,rim,recess,floor+.04f);
                Flat(bank,"Recess",floor+.04f,recess);

                // Keep the accepted relief art as a separate scenic mesh for the review swap.
                var relief = g.Add($"CellRelief_{id:00}",new Vector3(x,floor,z));
                var accent = Octagon(x,z,3.8f,3.8f,.9f,.9f);
                var shoulder = Inset(accent,x,z,.82f,.82f);
                var crest = Inset(accent,x,z,.32f,.32f);
                Belt(relief,"Faction",accent,floor+.05f,accent,23.68f);
                Belt(relief,"PaintedSteel",accent,23.68f,shoulder,24.02f);
                Solid(relief,"PaleSteel","Ivory",shoulder,24.02f,crest,24.66f);

                var lid = g.Add($"Cell_{id:00}",new Vector3(x,rim+.04f,z));
                var panel = Tile(x,z,tileW-1.76f,tileL-1.76f);
                Solid(lid,"Rim","Vent",panel,rim+.04f,panel,rim+.35f);
                var field = Inset(panel,x,z,.91f,.88f);
                Flat(lid,"Equipment",rim+.37f,field);
                Outline(lid,"Recess",rim+.385f,field,Inset(field,x,z,.92f,.86f));
                Line(lid,"PaleSteel",rim+.40f,P(x-1.8f,z),P(x+1.8f,z),.24f);
                g.Socket($"CellVisual_{id:00}",new Vector3(x,rim+.35f,z));
            }

            var service = g.Add("Aft_Service_Block",new Vector3(0,DeckY,-77));
            var shoulders = Octagon(0,-75,65,58,10,9);
            var landing = Inset(shoulders,0,-75,.9f,.91f);
            Solid(service,"Hull","Shoulder",shoulders,DeckY,landing,23.72f);
            var house = Octagon(0,-78,48,38,7.2f,6.6f);
            var eaves = Inset(house,0,-78,.96f,.93f,0,-.8f);
            var roof = Inset(eaves,0,-78,.947f,.935f);
            Belt(service,"Hull",house,23.69f,eaves,26.84f);
            Solid(service,"Equipment","DeckMid",eaves,26.84f,roof,27.33f);
            for (int bay=-1; bay<=1; bay++)
            {
                float x = bay*10.4f;
                ServiceDoor(service,"Recess",x,25.15f,7.9f,2.65f,.055f);
                ServiceDoor(service,"PaintedSteel",x,25.13f,6.95f,2.03f,.105f);
                ServiceDoor(service,"Vent",x,25.68f,5.7f,.36f,.15f);
                ServiceDoor(service,"Ivory",x+1.93f,24.62f,.59f,.24f,.16f);
            }
            Grille(service,-10.65f,-83.3f,27.32f,14.4f,17.1f,6);
            AccessPanel(service,10.7f,-84.4f,27.32f,14.4f,14.9f,"PaintedSteel");
            Box(service,"Vent",10.7f,27.49f,-74.7f,11.14f,.38f,2.5f);
            for (int side=-1; side<=1; side+=2)
            {
                var plenum = Octagon(side*27.5f,-85,8.2f,24,1.6f,4.0f);
                Solid(service,"Shoulder","Equipment",plenum,22f,Inset(plenum,side*27.5f,-85,.78f,.89f),25.03f);
                Line(service,"Vent",25.067f,P(side*27.5f,-90.8f),P(side*27.5f,-79.2f),1.4f);
                Line(service,"PaintedSteel",25.079f,P(side*27.5f,-90.3f),P(side*27.5f,-79.7f),.34f);
                Line(service,"Amber",23.752f,P(side*18.6f,-51.4f),P(side*20.8f,-56.5f),.47f);
            }
            Number(service,"Ivory",27.39f,-2.1f,-72.4f,1.3f,31);

            var transom = g.Add("Stern_Detail");
            foreach (float x in new[] {-16.3f,16.3f})
            {
                FacePanel(transom,"Recess",Vector3.back,new Vector3(x,12.02f,-149.07f),Vector3.right,14.9f,6.1f);
                for (int slat=0; slat<4; slat++)
                    FacePanel(transom,"Equipment",Vector3.back,new Vector3(x,10.1f+slat*1.35f,-149.19f),Vector3.right,13.9f,.52f);
            }
            FacePanel(transom,"Gunwale",Vector3.back,new Vector3(0,18.55f,-149.11f),Vector3.right,41f,.84f);
            FacePanel(transom,"Ivory",Vector3.back,new Vector3(0,11.95f,-149.19f),Vector3.right,2.9f,.46f);
        }

        private static void ServiceDoor(Part part,string paint,float x,float y,float width,float height,float offset)
        {
            float left = x-width*.5f, right = x+width*.5f;
            float low = y-height*.5f, high = y+height*.5f;
            float FaceZ(float at) => Mathf.LerpUnclamped(-59f,-61.13f,(at-23.69f)/3.15f)+offset;
            part.Polygon(paint,Vector3.forward,new Vector3(left,low,FaceZ(low)),new Vector3(right,low,FaceZ(low)),
                new Vector3(right,high,FaceZ(high)),new Vector3(left,high,FaceZ(high)));
        }

        private static void BuildBow(DC11Geometry g)
        {
            var fittings = g.Add("Auxiliary");
            foreach (int side in new[] {-1,1})
            {
                float x = side*16.8f;
                var bed = Octagon(x,112,12.8f,23.2f,3.7f,5.6f);
                Solid(fittings,"Hull","Shoulder",bed,DeckY,Inset(bed,x,112,.98f,.95f),23.45f);
                var raised = Octagon(x,111,8.8f,16,2.3f,4.3f);
                Solid(fittings,"Shoulder","Equipment",raised,23.43f,Inset(raised,x,111,.91f,.89f),25.24f);
                var slot = Octagon(x,111,3.9f,8.55f,.81f,1.32f);
                Flat(fittings,"Recess",25.273f,slot);
                Line(fittings,"Equipment",25.309f,P(x,107.3f),P(x,114.95f),.6f);
                foreach (float z in new[] {108.1f,113.8f})
                    Box(fittings,"PaintedSteel",x,25.25f,z,3.6f,.37f,.91f);
                var bulkhead = Octagon(side*31.7f,96,10.6f,24,2.7f,5.2f);
                Solid(fittings,"Hull","Shoulder",bulkhead,DeckY,Inset(bulkhead,side*31.7f,96,.86f,.91f),24.52f);
                AccessPanel(fittings,side*31.9f,95.2f,24.51f,5.4f,12.5f,"Equipment");
                foreach (float z in new[] {66.5f,87.6f})
                    Box(fittings,"Rim",side*34.8f,DeckY,z,2.15f,1.1f,3.4f);
            }
        }

        private static void BuildHullDetails(DC11Geometry g)
        {
            var plating = g.Add("Hull_Detail");
            foreach (int side in new[] {-1,1})
            {
                foreach (float z in new[] {-120f,-93f,-65f,-40f,-14f,12f,37f,61f,87f,106f})
                {
                    HullBand(plating,side,z,z+11.8f,11.8f,14.9f,"Rim",.12f);
                    HullBand(plating,side,z+.55f,z+11.2f,12.32f,14.28f,"Recess",.19f);
                    HullBand(plating,side,z+.65f,z+11.1f,13.79f,14.12f,"Equipment",.24f);
                }
                foreach (float center in new[] {-112f,-55f,2f,59f,110f})
                    HullBand(plating,side,center,center+.37f,7.15f,16.35f,"Rim",.115f);
            }
        }

        private static void HullBand(Part part,int side,float start,float end,float y0,float y1,string paint,float offset)
        {
            // Split markings at sheer stations so they follow the physical hull.
            float startSegment = start;
            foreach (var station in Profile)
            {
                if (station.Z <= startSegment || station.Z >= end) continue;
                HullPanel(part,side,startSegment,station.Z,y0,y1,paint,offset);
                startSegment = station.Z;
            }
            HullPanel(part,side,startSegment,end,y0,y1,paint,offset);
        }

        private static void HullPanel(Part part,int side,float start,float end,float y0,float y1,string paint,float offset)
        {
            var outward = side*Vector3.right;
            var a = Sample(Profile,start);
            var b = Sample(Profile,end);
            var gap = outward*offset;
            if (y0<15.7f && y1>15.7f)
            {
                HullPanel(part,side,start,end,y0,15.7f,paint,offset);
                y0 = 15.7f;
            }
            part.Polygon(paint,outward,HullPoint(a,side,y0)+gap,HullPoint(b,side,y0)+gap,
                HullPoint(b,side,y1)+gap,HullPoint(a,side,y1)+gap);
        }

        private static Vector3 HullPoint(Station station,int side,float y)
        {
            var sheer = new Level(15.7f,.864f,"Hull");
            var lower = y <= sheer.Y ? new Level(5,.749f,"Boot",0,5.6f) : sheer;
            var upper = y <= sheer.Y ? sheer : new Level(17.4f,.906f,"Hull");
            return Vector3.Lerp(Edge(station,lower,side),Edge(station,upper,side),Mathf.InverseLerp(lower.Y,upper.Y,y));
        }

        private static void DeckMarkings(DC11Geometry g)
        {
            var marking = g.Add("Deck_Markings");
            foreach (int side in new[] {-1,1})
            {
                DeckEdge(marking,Profile,side,-139,142,2.35f,.86f,"PaleSteel");
                DeckEdge(marking,Profile,side,-136,-118,5.4f,1.25f,"Faction");
                DeckEdge(marking,Profile,side,94,119,4.8f,.72f,"Faction");
                foreach (float center in new[] {-108f,-82f,-55f,-26f,0f,26f,56f,82f,105f,125f})
                {
                    var station = Sample(Profile,center);
                    float x = (side < 0 ? station.Port : station.Starboard) - side*3.1f;
                    Line(marking,"Ivory",DeckY+.098f,P(x,center),P(x-side*2.35f,center+.35f),.4f);
                }
                // Keep the side walkways open and mark only their transitions.
                foreach (float z in new[] {-108f,-96f,-69f,-58f,50f,57f,93f})
                    Line(marking,"Ivory",DeckMark,P(side*31f,z),P(side*31f,z+5.25f),.48f);
                foreach (float z in new[] {-116f,-109f,-51f,57f})
                    StripeRun(marking,DeckMark,side*21f,z,5,1.5f,1.9f,"Amber");
                Flat(marking,"DeckAft",DeckY+.02f,P(side*23.1f,66),P(side*25.8f,66),P(side*25.1f,99),P(side*20.9f,99));
                Flat(marking,"DeckAft",DeckY+.02f,P(side*20.9f,99),P(side*25.1f,99),P(side*21.3f,117),P(side*18.6f,117));
                for (int tick=0; tick<3; tick++)
                {
                    float z = 66.3f+tick*19.7f;
                    Line(marking,"PaintedSteel",DeckMark,P(side*22.2f,z),P(side*26.7f,z+.73f),.36f);
                }
                Line(marking,"Faction",DeckMark,P(side*8f,118),P(side*12.7f,123.4f),.96f);
            }
            Flat(marking,"Faction",DeckMark,P(-4.3f,124),P(4.3f,124),P(0,132));
            Number(marking,"Ivory",DeckMark,-4.05f,136,2.28f,11);
            Number(marking,"Ivory",DeckMark,-3.3f,56.2f,1.9f,10);
            Number(marking,"Amber",DeckMark,-2.7f,-111.5f,1.58f,32);
        }

        private static void AddDefenseModules(DC11Geometry g,GameObject baseline)
        {
            var stock = new[] {3,2,1,4};
            for (int i=0; i<stock.Length; i++)
            {
                float x = i%2 == 0 ? -41f : 41f;
                float z = i < 2 ? -76f : 76f;
                string sourceName = $"DefenseModule_{stock[i]:00}";
                var source = baseline.transform.Find(sourceName);
                var mesh = source.GetComponent<MeshFilter>().sharedMesh;
                var materials = source.GetComponent<MeshRenderer>().sharedMaterials;
                var pivot = new Vector3(x,DeckY,z);
                var module = g.Add($"DefenseModule_{i+1:00}",pivot);
                var seat = Octagon(x,z,15.4f,16.6f,2.85f,3.15f);
                Solid(module,"Hull","DeckMid",seat,DeckY,Inset(seat,x,z,.89f,.88f),DeckY+.35f);
                var geometryOffset = new Vector3(0,.29f,0);
                var vertices = mesh.vertices;
                for (int slot=0; slot<mesh.subMeshCount; slot++)
                {
                    string paint = DefensePaint(materials[slot].name);
                    var indices = mesh.GetTriangles(slot);
                    for (int j=0; j<indices.Length; j+=3)
                    {
                        Vector3 a = vertices[indices[j]], b = vertices[indices[j+1]], c = vertices[indices[j+2]];
                        Vector3 basePosition = pivot + geometryOffset;
                        module.Polygon(paint,Vector3.Cross(b-a,c-a),basePosition+a,basePosition+b,basePosition+c);
                    }
                }
                var stockSocket = baseline.transform.Find($"DefenseVisual_{stock[i]:00}");
                g.Socket($"DefenseVisual_{i+1:00}",pivot+geometryOffset+stockSocket.localPosition-source.localPosition);
            }
        }

        private static string DefensePaint(string name) => name switch
        {
            "DC01_HullDark" => "Rim",
            "DC01_Hull" => "Hull",
            "DC01_DeckRecess" => "Well",
            "DC01_Red" => "Faction",
            "DC01_Dark" => "Recess",
            "DC01_Panel" => "Equipment",
            "DC01_DeckRaised" => "PaintedSteel",
            "DC01_Armor" => "Shoulder",
            "DC01_Glass" => "Glass",
            "DC01_Light" => "Lamp",
            _ => throw new InvalidOperationException($"DC11b: no A2 material for {name}.")
        };

        private static void Grille(Part part,float x,float z,float y,float width,float length,int slats)
        {
            var frame = Octagon(x,z,width,length,width*.15f,.79f);
            var rim = Inset(frame,x,z,.94f,.965f);
            var opening = Inset(rim,x,z,.77f,.87f);
            Belt(part,"Rim",frame,y,rim,y+.63f);
            Outline(part,"PaintedSteel",y+.63f,rim,opening);
            WellWalls(part,"Vent",opening,y+.63f,opening,y+.051f);
            Flat(part,"Recess",y+.051f,opening);
            float gap = length*.75f/(slats+1);
            for (int i=1; i<=slats; i++)
                Box(part,"Equipment",x,y+.16f,z-length*.375f+i*gap,width*.741f,.37f,.48f);
        }

        private static void AccessPanel(Part part,float x,float z,float y,float width,float length,string paint)
        {
            var frame = Octagon(x,z,width,length,width*.12f,1.2f);
            var top = Inset(frame,x,z,.93f,.96f);
            Solid(part,"Rim",paint,frame,y,top,y+.26f);
            foreach (float end in new[] {-1f,1f})
                Box(part,"Rim",x,y+.25f,z+end*length*.28f,width*.44f,.24f,.68f);
            Line(part,"PaintedSteel",y+.291f,P(x-width*.28f,z-.67f),P(x+width*.28f,z-.67f),.32f);
        }

        private static void FacePanel(Part part,string paint,Vector3 normal,Vector3 center,Vector3 axis,float width,float height)
        {
            Vector3 tangent = axis * (width*.5f);
            Vector3 vertical = Vector3.up * (height*.5f);
            part.Polygon(paint,normal,center-tangent-vertical,center+tangent-vertical,
                center+tangent+vertical,center-tangent+vertical);
        }

        private static void StripeRun(Part part,float y,float x,float z,int count,float spacing,float depth,string paint)
        {
            for (int i=0; i<count; i++)
            {
                float start = x+(i-(count-1)*.5f)*spacing;
                Line(part,paint,y,P(start,z),P(start+.68f,z+depth),.57f);
            }
        }
    }
}
