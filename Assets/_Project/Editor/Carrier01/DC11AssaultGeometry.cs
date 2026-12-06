using UnityEngine;
using static AirCombat.DC11Geometry;

namespace AirCombat
{
    // Broad armoured shoulders, a raked asymmetric island and a clipped stem.
    // The upper belt ties the wing structures into the hull and the aft block.
    internal static class DC11AssaultGeometry
    {
        private static readonly Station[] Profile =
        {
            new(-132,-35,31),new(-125,-48,42),new(-112,-61,56),new(-88,-68,63),
            new(-64,-65,66),new(-43,-58,67),new(-12,-58,69),new(23,-62,68),
            new(49,-65,61),new(68,-62,56),new(90,-49,48),new(108,-35,38),
            new(125,-20,26),new(137,-6,16),new(142,1,9)
        };

        internal static DC11Geometry Build()
        {
            var g=new DC11Geometry();
            g.Color("Keel","17222A"); g.Color("Boot","603C3B"); g.Color("Hull","404C55",.27f);
            g.Color("Shoulder","59646A",.23f); g.Color("Armor","78837F",.27f);
            g.Color("Rim","1F2931",.29f); g.Color("Edge","A2AEA5",.24f);
            g.Color("Deck","465155",.15f); g.Color("DeckMid","333F46",.16f);
            g.Color("Aft","52585A",.19f); g.Color("Well","19272F");
            g.Color("Platform","5B6364",.23f); g.Color("Bay","333F44");
            g.Color("LiftEdge","BF7761"); g.Color("Guide","C7C4AF");
            g.Color("Ivory","E3D8B9"); g.Color("Faction","BC5347"); g.Color("Oxide","7D443D");
            g.Color("Glass","253F48",.54f,.16f); g.Color("Sill","496268",.39f);
            g.Color("Equipment","686F69"); g.Color("Vent","242F34");
            g.Hull(Profile,new[] {new Level(-10,.39f,"Keel",12f,21.5f),new Level(-1.0f,.59f,"Keel",7.5f,14.5f),
                new Level(2.4f,.65f,"Boot",5f,10f),new Level(7.7f,.735f,"Hull",0f,6f),new Level(12.0f,.798f,"Rim"),
                new Level(18.6f,.966f,"Armor"),new Level(20.3f,1.022f,"Shoulder"),new Level(21.3f,1.014f,"Rim"),
                new Level(DeckY,1,"Edge")});
            g.Deck(Profile,"Deck","Aft","DeckMid","DeckMid");
            g.Lift(true);
            Shoulders(g);
            Island(g);
            AftCompartment(g);
            DeckIdentity(g);
            return g;
        }

        private static void Shoulders(DC11Geometry g)
        {
            var port=g.Add("Gallery_Port");
            var plan=new[] {P(-60,30),P(-54,-33),P(-47,-56),P(-34,-63),P(-32,7),P(-37,54),P(-48,65),P(-57,52)};
            var rail=Inset(plan,-44,3,.83f,.92f,-1,1.7f);
            Solid(port,"Shoulder","Armor",plan,22f,rail,26.8f);
            var step=new[] {P(-52,-32),P(-45,-48),P(-38,-51),P(-36,7),P(-40,44),P(-45,51),P(-49,38)};
            Solid(port,"Hull","Shoulder",step,26.6f,Inset(step,-44,0,.80f,.89f,1.0f),29.25f);
            for(int i=0;i<5;i++)
            {
                float z=-21+i*12f;
                var bay=Octagon(-44.15f,z,5.9f,8.05f,1.42f,2.1f);
                Flat(port,"Rim",29.281f,bay);
                for(int s=0;s<3;s++) Line(port,"Equipment",29.308f,P(-46.4f,z-2.0f+s*2),P(-41.9f,z-2.0f+s*2),.46f);
            }
            Line(port,"Faction",29.29f,P(-41.3f,-38.5f),P(-42.0f,-30.8f),1.2f);
            var stb=g.Add("Gallery_Starboard");
            var shoulder=new[] {P(31,-50),P(56,-57),P(63,-41),P(64,15),P(56,42),P(42,43),P(31,26)};
            Solid(stb,"Hull","Armor",shoulder,22f,Inset(shoulder,46,-7,.89f,.91f),27.25f);
            var rear=Octagon(44,-48,20.9f,12.2f,5.3f,3.8f);
            Solid(stb,"Shoulder","Equipment",rear,26.20f,Inset(rear,44,-48,.86f,.86f,-1.7f,1.5f),30.1f);
            var face=g.Add("Hull_Detail");
            foreach(int side in new[] {-1,1})
            {
                foreach(float z in new[] {-103f,-73,-39,8,34,58,79,99})
                {
                    SideInset(face,Profile,side,z,z+8.15f,13.7f,16.3f,.8413f,.9077f,"Hull",.16f);
                    SideInset(face,Profile,side,z+1,z+6.6f,14.4f,15.0f,.8591f,.8744f,"Rim",.25f);
                }
                SideInset(face,Profile,side,-85,-69,5.2f,6.12f,.6949f,.7097f,"Faction",.16f);
                SideInset(face,Profile,side,24,46,16.7f,17.35f,.9176f,.9342f,"Faction",.22f);
                foreach (var panel in new[] {new Vector2(-85,-46),new Vector2(-34,-8),new Vector2(26,54)})
                {
                    float z=panel.x;
                    foreach(var station in Profile)
                    {
                        if(station.Z<=z || station.Z>=panel.y) continue;
                        SideInset(face,Profile,side,z,station.Z,16.1f,16.72f,.9024f,.9182f,"Rim",.19f);
                        z=station.Z;
                    }
                    SideInset(face,Profile,side,z,panel.y,16.1f,16.72f,.9024f,.9182f,"Rim",.19f);
                }
            }
            var aftShoulder=g.Add("Stern_Armor");
            foreach(int side in new[] {-1,1})
            {
                var trace=new[] {P(side*24.1f,-122),P(side*37,-119),P(side*47,-108),
                    P(side*49.7f,-94),P(side*35.2f,-108),P(side*25,-114)};
                var crest=Inset(trace,side*36.5f,-109,.85f,.86f,-side*.9f,0f);
                Solid(aftShoulder,"Hull","Armor",trace,22.0f,crest,25.9f);
                Line(aftShoulder,"Faction",25.931f,P(side*29.1f,-117.0f),P(side*39.3f,-109),1.26f);
            }
            int id=1;
            foreach(var p in new[] {P(-45,-80),P(47,-85),P(-44,72),P(39,70)})
            {
                var unit=g.Add($"DefenseModule_{id:00}",V(p,22));
                var seat=Octagon(p.x,p.y,15.5f,18.5f,4.8f,4.1f);
                var inset=Inset(seat,p.x,p.y,.9f,.82f,-Mathf.Sign(p.x)*1.1f,1.4f);
                Solid(unit,"Shoulder","Rim",seat,22,inset,24.8f);
                var box=Octagon(p.x-Mathf.Sign(p.x)*1.25f,p.y,9.4f,9.7f,2.4f,2.1f);
                var top=Inset(box,p.x,p.y,.75f,.76f,0,1.9f);
                Solid(unit,"Hull","Armor",box,24.77f,top,29.3f);
                Line(unit,"Vent",29.33f,P(p.x-2.7f,p.y+2),P(p.x+2.7f,p.y+2),1.54f);
                Line(unit,"Faction",29.34f,P(p.x-2.4f,p.y+3.4f),P(p.x+2.4f,p.y+3.4f),.47f);
                g.Socket($"DefenseVisual_{id:00}",V(p,24.8f));
                id++;
            }
        }

        private static void Island(DC11Geometry g)
        {
            var m=g.Add("Island",new Vector3(45,22,-4));
            var foot=new[] {P(33,-35),P(53,-42),P(59,-27),P(59,12),P(46,34),P(34,28),P(31,14),P(31,-20)};
            var core=Inset(foot,45,-6,.90f,.83f,-1.1f,3.7f);
            Solid(m,"Shoulder","Armor",foot,26.97f,core,34f);
            var cab=new[] {P(33.3f,-21),P(51,-28),P(55.8f,-15),P(55.6f,11),P(43.2f,31),P(33.5f,24),P(29.8f,11),P(29.9f,-7)};
            var window=Inset(cab,43,0,.93f,.87f,-.5f,3.1f);
            var roof=Inset(cab,43,0,.77f,.81f,-2.45f,5.8f);
            Belt(m,"Armor",cab,33.6f,window,42.85f);
            Belt(m,"Glass",window,42.85f,roof,48.25f);
            var prow=Inset(roof,40,4,1.10f,1.10f,.45f,.45f);
            Belt(m,"Rim",roof,48.25f,prow,48.85f);
            Solid(m,"Edge","Shoulder",prow,48.85f,Inset(prow,42,6,.83f,.92f),50.25f);
            for(int i=0;i<window.Length;i++)
            {
                int j=(i+1)%window.Length;
                Vector2 n=((window[i]+window[j])*.5f-P(43,3)).normalized*.071f;
                var outward=V(n,0);
                float split=(i==2 || i==6) ? .36f : .52f;
                m.Polygon("Sill",outward,V(Vector2.Lerp(window[i],window[j],split-.037f)+n,42.91f),
                    V(Vector2.Lerp(window[i],window[j],split+.037f)+n,42.91f),
                    V(Vector2.Lerp(roof[i],roof[j],split+.037f)+n,48.18f),
                    V(Vector2.Lerp(roof[i],roof[j],split-.037f)+n,48.18f));
            }
            var riser=Octagon(44.3f,-3.3f,12.3f,13.4f,3.15f,3.7f);
            Solid(m,"Hull","Armor",riser,50.2f,Inset(riser,44,-3,.55f,.59f,-1.8f,2f),59.15f);
            var scanner=new[] {P(34.1f,-4),P(48,-6.8f),P(52.4f,-3),P(49.8f,2.6f),P(37.8f,3.65f),P(32.3f,1.4f)};
            Solid(m,"Rim","Edge",scanner,58.8f,Inset(scanner,42,0,.92f,.86f,.15f,1.5f),61.3f);
            Box(m,"Equipment",45,58.5f,-5.7f,1.06f,6.25f,1f);
            Box(m,"Faction",45,64.7f,-5.7f,1.34f,.65f,1.22f);
            g.Socket("BridgeVisual",new Vector3(40,46,19));
        }

        private static void AftCompartment(DC11Geometry g)
        {
            var block=g.Add("Cell_Bank",new Vector3(0,22,-69));
            var pier=new[] {P(-25,-100),P(15,-102),P(29,-84),P(29,-62),P(15,-48),P(-22,-50),P(-33,-68),P(-33,-86)};
            var upper=Inset(pier,-2,-73,.91f,.92f,-.8f,1f);
            Solid(block,"Hull","Rim",pier,22,upper,25.25f);
            foreach(int side in new[] {-1,1})
            {
                var flare=new[] {P(side*22,-94),P(side*28,-85),P(side*29,-66),P(side*19,-54),P(side*18,-82)};
                Solid(block,"Shoulder","Armor",flare,24.4f,Inset(flare,side*23,-76,.89f,.88f),26.5f);
            }
            int id=1;
            foreach(float z in new[] {-86f,-68f})
                foreach(float x in new[] {-14f,-1f,12f})
                {
                    var lid=g.Add($"Cell_{id:00}",new Vector3(x,25.25f,z));
                    var outline=Octagon(x,z,11.3f,14.6f,2.85f,4.4f);
                    var top=Inset(outline,x,z,.88f,.84f,0,1.2f);
                    Solid(lid,"Shoulder","Equipment",outline,25.25f,top,26.65f);
                    Line(lid,"Rim",26.68f,P(x-3.1f,z+3.3f),P(x+3.1f,z+3.3f),1f);
                    Line(lid,"Edge",26.69f,P(x-2.45f,z-3),P(x+2.45f,z-3),.40f);
                    g.Socket($"CellVisual_{id:00}",new Vector3(x,26.65f,z));
                    id++;
                }
            var vent=g.Add("Stern_Recesses");
            foreach(float x in new[] {-18f,13.75f})
            {
                vent.Polygon("Rim",Vector3.back,new Vector3(x-6,9,-132.08f),new Vector3(x+6,9,-132.08f),
                    new Vector3(x+8,17,-132.08f),new Vector3(x-8,17,-132.08f));
                for(int k=0;k<4;k++)
                    vent.Polygon("Armor",Vector3.back,new Vector3(x-5.0f,10.5f+k*1.52f,-132.14f),
                        new Vector3(x+5.0f,10.5f+k*1.52f,-132.14f),new Vector3(x+6.0f,10.98f+k*1.52f,-132.14f),
                        new Vector3(x-6.0f,10.98f+k*1.52f,-132.14f));
            }
        }

        private static void DeckIdentity(DC11Geometry g)
        {
            var m=g.Add("Deck_Markings");
            foreach(int side in new[] {-1,1})
            {
                DeckEdge(m,Profile,side,-124,129,1.8f,1.02f,"Guide");
                DeckEdge(m,Profile,side,72,110,4.1f,2.5f,"Oxide");
                DeckEdge(m,Profile,side,-110,-91,4.1f,2.75f,"Faction");
                Line(m,"Ivory",22.048f,P(side*32f,53),P(side*20f,69),.71f);
                Line(m,"Faction",22.048f,P(side*33f,56),P(side*22f,73),1.42f);
            }
            // House sign, shaped as two folded pennants pointing to the stem.
            Flat(m,"Faction",22.028f,P(-21,65),P(-3,74),P(-3,101),P(-13,86));
            Flat(m,"Faction",22.028f,P(21,65),P(13,86),P(3,101),P(3,74));
            Flat(m,"Ivory",22.034f,P(-10,90),P(0,108),P(10,90),P(0,96.2f));
            Number(m,"Ivory",22.046f,-3.72f,114,4.8f,27);
            var station=Octagon(-1,-114.6f,40,23.2f,9.3f,5.4f);
            Flat(m,"DeckMid",22.018f,station);
            Outline(m,"Ivory",22.04f,station,Inset(station,-1,-114.6f,.92f,.87f));
            for(int i=0;i<3;i++)
                Line(m,"Faction",22.042f,P(-10+i*7f,-120),P(-7+i*7f,-115),1.32f);
            var auxiliary=g.Add("Auxiliary");
            foreach(int side in new[] {-1,1})
            {
                var nose=Octagon(side*27,92,10,17,2.8f,4.6f);
                Solid(auxiliary,"Shoulder","Armor",nose,22,Inset(nose,side*27,92,.73f,.83f,-side*1.6f,1.8f),25.85f);
                Line(auxiliary,"Rim",25.882f,P(side*26,89),P(side*26,96),1.45f);
            }
        }
    }
}
