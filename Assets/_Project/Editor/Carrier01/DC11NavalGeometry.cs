using UnityEngine;
using static AirCombat.DC11Geometry;

namespace AirCombat
{
    // Narrow stem, curved sheer and a single offset island. The working deck
    // divides into bow, lift and recovery zones, each with its own visual weight.
    internal static class DC11NavalGeometry
    {
        private static readonly Station[] Profile =
        {
            new(-149,-30,30),new(-145,-41,41),new(-137,-48,48),new(-123,-52,52),
            new(-100,-53.4f,53.4f),new(-65,-54.4f,54.4f),new(-39,-54.7f,54.7f),
            new(0,-55,55),new(39,-54.8f,54.8f),new(66,-53,53),new(83,-50,50),
            new(96,-46,46),new(111,-39.5f,39.5f), new(123,-30.8f,30.8f),
            new(135,-20,20),new(145,-9.6f,9.6f),new(151,-2.25f,2.25f)
        };

        internal static DC11Geometry Build()
        {
            var g=new DC11Geometry();
            g.Color("Keel","182D39"); g.Color("Boot","283E4A"); g.Color("Hull","496473",.26f);
            g.Color("Shoulder","5B7480"); g.Color("Rim","253743"); g.Color("Edge","91A6AC",.29f);
            g.Color("Deck","495D65",.17f); g.Color("DeckMid","384E59",.15f);
            g.Color("DeckAft","405662",.15f); g.Color("Well","192A36");
            g.Color("Platform","60767E"); g.Color("Bay","384B55");
            g.Color("LiftEdge","D8AA63"); g.Color("Guide","DDE2D0");
            g.Color("Ivory","E2E4D9"); g.Color("Faction","A94A45");
            g.Color("Glass","253F4C",.56f,.16f); g.Color("GlassPale","496874",.47f,.10f);
            g.Color("Equipment","687B81",.29f); g.Color("Vent","263743");
            g.Hull(Profile,new[] {new Level(-9,.38f,"Keel",12f,19f),new Level(-.7f,.68f,"Keel",6.4f,11.8f),
                new Level(1.7f,.7f,"Boot",4.4f,9.3f),new Level(5,.758f,"Boot",0f,5.6f),new Level(15.7f,.857f,"Hull"),
                new Level(19.2f,.943f,"Shoulder"),new Level(20.3f,.993f,"Rim"),new Level(21.3f,1.014f,"Edge"),
                new Level(DeckY,1,"Shoulder")});
            g.Deck(Profile,"Deck","DeckAft","DeckMid","DeckMid");
            g.Lift(false);
            Island(g);
            DeckServices(g);
            AftCompartment(g);
            Marking(g);
            return g;
        }

        private static void Island(DC11Geometry g)
        {
            const float x=39.7f, z=20f;
            var m=g.Add("Island",new Vector3(x,DeckY,z));
            var fairing=new[] {P(31,-35),P(43,-39),P(50,-28),P(50,42),P(45,64),P(35,59),P(30,42),P(30,-19)};
            Solid(m,"Shoulder","Equipment",fairing,DeckY,Inset(fairing,x,9f,.89f,.88f),25.1f);
            var lower=Octagon(x,z,17.4f,59f,3.8f,7.1f);
            var mid=Inset(lower,x,z,.87f,.88f,-.5f,1.5f);
            Solid(m,"Hull","Shoulder",lower,25.08f,mid,32.8f);
            var tower=Octagon(x-.2f,30.3f,16.9f,35f,3.75f,5.6f);
            var top=Inset(tower,x,30.3f,.87f,.89f,-1.05f,.75f);
            var glassStart=Inset(tower,x,30.3f,.94f,.95f,-.55f,.5f);
            Belt(m,"Shoulder",tower,32.65f,glassStart,39.0f);
            Belt(m,"Glass",glassStart,39.0f,top,43.6f);
            var brow=Inset(top,x-1,31,1.06f,1.09f);
            Belt(m,"Rim",top,43.6f,brow,44.1f);
            Solid(m,"Edge","Equipment",brow,44.1f,Inset(brow,x-1,31,.91f,.93f),45.2f);
            // Mullions follow the faceted glass, with glints grouped on the front.
            for(int i=0;i<glassStart.Length;i++)
            {
                int j=(i+1)%glassStart.Length;
                Vector2 n=((glassStart[i]+glassStart[j])*.5f-P(x,30.3f)).normalized*.065f;
                var outward=V(n,0);
                int bays=i==2 || i==6 ? 4 : 2;
                for(int k=1;k<bays;k++)
                {
                    float t=(float)k/bays;
                    m.Polygon("Shoulder",outward,V(Vector2.Lerp(glassStart[i],glassStart[j],t-.025f)+n,39.06f),
                        V(Vector2.Lerp(glassStart[i],glassStart[j],t+.025f)+n,39.06f),
                        V(Vector2.Lerp(top[i],top[j],t+.025f)+n,43.55f),V(Vector2.Lerp(top[i],top[j],t-.025f)+n,43.55f));
                }
            }
            var mast=Octagon(39,24,7.8f,12,1.8f,2.5f);
            Solid(m,"Hull","Equipment",mast,45.1f,Inset(mast,39,24,.47f,.58f,0,-1.5f),54.9f);
            var sensor=Octagon(38.8f,24.3f,13.2f,4.1f,1.18f,.74f);
            Solid(m,"Rim","Edge",sensor,54.7f,Inset(sensor,38.8f,24.3f,.92f,.85f),57.6f);
            Box(m,"Equipment",41.5f,55.6f,18.3f,1.1f,7.6f,1.05f);
            Box(m,"Faction",41.5f,62.9f,18.3f,1.35f,.48f,1.15f);
            Box(m,"Edge",38.5f,49.8f,22f,12.7f,.65f,.85f);
            for(int i=0;i<4;i++) Box(m,"Vent",35.6f+i*2.35f,32.77f,1.4f,1.24f,.27f,8.4f);
            var vent=Octagon(42,-3,9.4f,14.4f,2.4f,3.7f);
            Solid(m,"Hull","Rim",vent,30.1f,Inset(vent,42,-3,.82f,.81f),36.6f);
            g.Socket("BridgeVisual",new Vector3(x-1,42,38));
        }

        private static void DeckServices(DC11Geometry g)
        {
            var service=g.Add("Gallery_Port");
            var port=new[] {P(-49,-54),P(-38,-51),P(-33,-39),P(-33,47),P(-38,63),P(-46,54),P(-50,26),P(-50,-37)};
            Solid(service,"Hull","Equipment",port,22.02f,Inset(port,-42,5,.88f,.93f),25.0f);
            for(int i=0;i<7;i++)
            {
                float z=-35+i*11.5f;
                var opening=Octagon(-41.5f,z,5.8f,5.0f,1.15f,.95f);
                Flat(service,"Vent",25.024f,opening);
                Line(service,"Edge",25.051f,P(-43.8f,z),P(-39.25f,z),.38f);
            }
            var utility=g.Add("Auxiliary");
            foreach(int side in new[] {-1,1})
            {
                var plate=Octagon(side*13.8f,111f,11.3f,17.8f,2.3f,4.1f);
                Solid(utility,"Shoulder","Equipment",plate,22.03f,Inset(plate,side*13.8f,111,.83f,.85f),24.75f);
                Line(utility,"Vent",24.785f,P(side*13.8f,105.5f),P(side*13.8f,116.8f),2.6f);
            }
            int iPod=1;
            foreach(float z in new[] {-76f,76f})
                foreach(int side in new[] {-1,1})
                {
                    float x=side*41f;
                    var m=g.Add($"DefenseModule_{iPod:00}",new Vector3(x,22,z));
                    var seat=Octagon(x,z,14f,16.5f,3.0f,3.8f);
                    var top=Inset(seat,x,z,.73f,.71f,-side*.75f);
                    Solid(m,"Shoulder","Rim",seat,22,top,24.1f);
                    var shell=Octagon(x-side*.8f,z,8.6f,8.2f,1.78f,2.08f);
                    Solid(m,"Hull","Equipment",shell,24.08f,Inset(shell,x,z,.74f,.85f,-side*.6f),28.3f);
                    Box(m,"Glass",x-side*2.7f,26.8f,z+1.1f,2.6f,.68f,3.7f);
                    g.Socket($"DefenseVisual_{iPod:00}",new Vector3(x,24.1f,z));
                    iPod++;
                }
            var belt=g.Add("Hull_Detail");
            foreach(int side in new[] {-1,1})
            {
                var shoulder=new[] {P(side*30.4f,74),P(side*38.9f,79),P(side*41.5f,90),
                    P(side*33.3f,108),P(side*27.2f,112),P(side*29.8f,93)};
                var cap=Inset(shoulder,side*34.7f,92,.89f,.88f);
                Solid(utility,"Shoulder","DeckMid",shoulder,22f,cap,24.03f);
                Line(utility,"Guide",24.058f,P(side*34.7f,81),P(side*34.35f,91.6f),.47f);
                Line(utility,"Guide",24.058f,P(side*34.35f,91.6f),P(side*29.9f,102.2f),.47f);
                foreach (float z in new[] {-107f,-85,-57,-36,-13,10,31,53,70,100,114})
                    SideInset(belt,Profile,side,z,z+3.1f,13.2f,14.0f,.8339f,.8413f,"Vent",.13f);
                foreach(float z in new[] {-92f,-68f,42.5f,64.5f})
                {
                    SideInset(belt,Profile,side,z,z+13f,11.8f,14.55f,.8210f,.8464f,"Rim",.18f);
                    SideInset(belt,Profile,side,z+.4f,z+12.6f,14.52f,15.0f,.8461f,.8505f,"Edge",.21f);
                }
            }
        }

        private static void AftCompartment(DC11Geometry g)
        {
            var basePart=g.Add("Cell_Bank",new Vector3(0,22,-68));
            var baseShape=Octagon(0,-68,30,39,4.2f,5.8f);
            var upper=Inset(baseShape,0,-68,.88f,.94f);
            Solid(basePart,"Shoulder","Vent",baseShape,22,upper,23.05f);
            int id=1;
            foreach(float z in new[] {-79f,-67f,-55f})
                foreach(float x in new[] {-6.7f,6.7f})
                {
                    var lid=g.Add($"Cell_{id:00}",new Vector3(x,23.05f,z));
                    var lip=Octagon(x,z,10.8f,10.2f,1.68f,1.57f);
                    Solid(lid,"Rim","Equipment",lip,23.05f,Inset(lip,x,z,.91f,.90f),23.67f);
                    Line(lid,"Edge",23.695f,P(x-2.8f,z+2.7f),P(x+2.8f,z+2.7f),.30f);
                    g.Socket($"CellVisual_{id:00}",new Vector3(x,23.67f,z));
                    id++;
                }
            var aft=g.Add("Stern_Recesses");
            var bulwarks=g.Add("Stern_Bulwarks");
            foreach(int side in new[] {-1,1})
            {
                var footing=new[] {P(side*22,-143),P(side*37,-142),P(side*44,-133),P(side*47.7f,-112),
                    P(side*44,-105),P(side*40,-121),P(side*32,-135)};
                Solid(bulwarks,"Hull","Shoulder",footing,22,Inset(footing,side*37,-126,.93f,.93f),24.8f);
            }
            foreach(float x in new[] {-16.8f,16.8f})
            {
                aft.Polygon("Vent",Vector3.back,new Vector3(x-7,8,-149.09f),new Vector3(x+7,8,-149.09f),
                    new Vector3(x+8,15.2f,-149.09f),new Vector3(x-8,15.2f,-149.09f));
                for(int j=0;j<4;j++) aft.Polygon("Hull",Vector3.back,new Vector3(x-6.4f,9+j*1.6f,-149.15f),
                    new Vector3(x+6.4f,9+j*1.6f,-149.15f),new Vector3(x+6.4f,9.45f+j*1.6f,-149.15f),
                    new Vector3(x-6.4f,9.45f+j*1.6f,-149.15f));
            }
        }

        private static void Marking(DC11Geometry g)
        {
            var m=g.Add("Deck_Markings");
            foreach(int side in new[] {-1,1})
            {
                DeckEdge(m,Profile,side,-142,141,2.1f,1.12f,"Guide");
                DeckEdge(m,Profile,side,-128,-93,4.0f,.75f,"Faction");
                DeckEdge(m,Profile,side,51,127,3.35f,.69f,"Equipment");
                foreach(float z in new[] {-115f,-98,-88,49,60,93,109})
                {
                    var width=Sample(Profile,z);
                    float x=(side<0?width.Port:width.Starboard)-side*3.2f;
                    Line(m,"Ivory",22.048f,P(x,z),P(x-side*2.7f,z),.38f);
                }
                Line(m,"Guide",22.031f,P(side*31.5f,-51),P(side*31.5f,-8),.54f);
                Line(m,"Guide",22.031f,P(side*31.5f,2),P(side*31.5f,48),.54f);
                Line(m,"Faction",22.04f,P(side*25.5f,77),P(side*13.1f,95),1.05f);
            }
            var spot=Octagon(0,-117.0f,37,35,10.8f,9.0f);
            Flat(m,"DeckMid",22.015f,spot);
            Outline(m,"Guide",22.034f,spot,Inset(spot,0,-117,.91f,.91f));
            Line(m,"Ivory",22.036f,P(-6,-117),P(6,-117),1.05f);
            Line(m,"Ivory",22.036f,P(0,-123),P(0,-111),1.05f);
            Number(m,"Ivory",22.045f,-9.15f,119f,5.8f,11);
            Flat(m,"Faction",22.038f,P(-6,102),P(6,102),P(0,111));
        }
    }
}
