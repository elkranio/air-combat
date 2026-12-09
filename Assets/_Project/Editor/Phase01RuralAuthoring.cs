using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace AirCombat
{
    public static partial class Phase01FrontierAuthoring
    {
        private const string Rural = "RuralInfrastructure";
        public const string RuralScene = Polish+"Phase01_RuralInfrastructure_Review.unity";

        [MenuItem("Air Combat/Authoring/Phase 01/Build Rural Infrastructure review")]
        public static void BuildRural() => BuildReview(RuralScene,Rural,b => b.RuralSite());

        private sealed partial class Author
        {
            public GameObject RuralSite()
            {
                var tiles = Tint("Weathered red tile", Red, new Color(.49f,.26f,.19f));
                var greenMetal = Tint("Farm painted steel", Roof, new Color(.27f,.43f,.36f));
                var barnCladding = Tint("Barn painted boards", Cream, new Color(.47f,.29f,.22f));
                var lane = SavePrefab("RegionalLanesAndYards",RuralLanes);
                var workers = SavePrefab("SingleStoreyCottage", t => Dwelling(t,"Cottage",10.8f,8.0f,3.8f,tiles,false));
                var family = SavePrefab("TwoStoreyFarmhouse", t => Dwelling(t,"Farmhouse",10.5f,8.2f,6.1f,greenMetal,true));
                var roadside = SavePrefab("RoadHouse", t => Dwelling(t,"RoadHouse",13.8f,7.3f,4.35f,Roof,false));
                var barn = SavePrefab("GambrelBarn",t=>Barn(t,tiles,barnCladding));
                var greenhouse = SavePrefab("MarketGreenhouse",Greenhouse);
                var silo = SavePrefab("GrainSilo",Silo);
                var tractor = SavePrefab("FarmTractor", t => Tractor(t,greenMetal));
                var windpump = SavePrefab("FarmWindpump",Windpump);
                var workshop = SavePrefab("RegionalRepairShop",RepairShop);
                var water = SavePrefab("RegionalWaterTower",WaterTower);
                var turbine = SavePrefab("RegionalWindTurbine",WindTurbine);
                var station = SavePrefab("RoadsideFuelStop",FuelStop);
                var bus = SavePrefab("RoadsideBusShelter",BusShelter);
                var van = SavePrefab("CivilDeliveryVan",t=>CivilVehicle(t,"CivilDeliveryVan",greenMetal));
                var car = SavePrefab("CivilHatchback",t=>CivilVehicle(t,"CivilHatchback",tiles));
                var flatbed = SavePrefab("CivilFlatbed",t=>CivilVehicle(t,"CivilFlatbed",Equipment));
                var crops = SavePrefab("MarketGarden",MarketGarden);
                return SavePrefab(Rural, root =>
                {
                    On(lane,root,0,0,y:0);
                    var farm = Group("Dairy and grain farm",root).transform;
                    On(barn,farm,-77,28,12);
                    On(family,farm,-100,9,16);
                    On(silo,farm,-65,38,-8);
                    On(silo,farm,-59,37,8);
                    On(greenhouse,farm,-54,18,3);
                    On(tractor,farm,-71,13,116);
                    On(windpump,farm,-99,35,-12);
                    Existing(Project+"Prefabs/Environment/WH03_SupplyShelter",farm,-84,Deck,44,180,.68f);
                    On(crops,farm,-44,37,8,y:.08f);

                    var village = Group("Roadside hamlet",root).transform;
                    On(workers,village,-31,-28,179);
                    On(family,village,-13,-30,166);
                    On(roadside,village,10,-23,196);
                    On(workers,village,27,-26,163);
                    On(car,village,-21,-21,99);
                    On(car,village,19,-22,16);
                    On(station,village,-9,24,3);
                    On(bus,village,11,11,3);
                    On(van,village,-5,13,96);

                    var industry = Group("Regional service and power yard",root).transform;
                    On(workshop,industry,57,38,5);
                    Existing(Project+"Prefabs/Environment/WH02_EquipmentShelter",industry,86,Deck,35,180,.83f);
                    Existing(Project+"Prefabs/Environment/PG04_Switchyard",industry,61,Deck,55,8,.78f);
                    Existing(Project+"Prefabs/Environment/PG01_Transformer",industry,78,Deck,52,-9,.82f);
                    On(water,industry,94,50,24);
                    On(turbine,industry,106,35,-32);
                    On(flatbed,industry,76,23,-75);
                    Existing(FieldSites+"ENV04_E_Pallet",industry,86,Deck,22,82,.89f);
                });
            }

            private Material Tint(string name,Material template,Color color)
            {
                var path=art+"/"+name+".mat";
                var material=AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!material)
                {
                    material=new Material(template) {name=name};
                    material.SetColor("_BaseColor",color);
                    material.SetColor("_Color",color);
                    AssetDatabase.CreateAsset(material,path);
                }
                return material;
            }

            private void RuralLanes(Transform root)
            {
                var path=new[] {XY(-166,-39),XY(-138,-31),XY(-111,-18),XY(-85,-7),XY(-60,-4),
                    XY(-29,-12),XY(-3,-8),XY(20,1),XY(48,11),XY(82,9),XY(111,5),XY(130,29),XY(161,60)};
                var farmLane=new[] {XY(-110,-18),XY(-106,-3),XY(-100,8),XY(-90,14),XY(-76,15),XY(-65,23),XY(-64,34)};
                var villageLane=new[] {XY(-36,-9),XY(-34,-19),XY(-22,-21.5f),XY(-1,-18),XY(22,-14.5f),XY(27,-9),XY(29,4)};
                var industryLane=new[] {XY(90,8),XY(85,16),XY(73,24),XY(57,24),XY(42,27)};
                var stationLane=new[] {XY(-28,-11),XY(-23,2),XY(-17,11),XY(-10,14),XY(3,14),XY(7,7),XY(3,-6)};
                var m=new Phase01SceneryMesh();
                Ribbon(m,Shoulder,path,10,.19f,true);
                Ribbon(m,Road,path,7.2f,.24f,true);
                foreach (var branch in new[] { villageLane,industryLane,stationLane })
                {
                    Ribbon(m,Shoulder,branch,6,.09f,true);
                    Ribbon(m,Road,branch,4.8f,.235f,true);
                }
                Ribbon(m,Shoulder,farmLane,5.7f,.13f,true);
                m.Floor(Shoulder,-89,18,-55,46,.115f);
                m.Floor(Shoulder,-109,2,-91,17,.115f);
                m.Floor(Shoulder,-38,-34,33,-19,.09f);
                m.Floor(Concrete,-22,12,4,30,.19f);
                m.Floor(Road,43,20,99,47,.125f);
                m.Floor(Concrete,46,26,96,46,.17f);
                m.Floor(Shoulder,47,47,94,59,.11f);
                Model("VillagePaving","Regional road, branches and yards",root,m);

                var small=new Phase01SceneryMesh();
                for (int i=0;i<8;i++)
                    small.Floor(White,49+i*5,25.2f,49.19f+i*5,29.3f,.181f);
                for (int i=0;i<7;i++)
                    small.Floor(White,-4+i*.52f,15.8f,-3.78f+i*.52f,17.7f,.208f);
                Fence(small,new Vector3(-112,0,24),new Vector3(-96,0,40),6);
                Fence(small,new Vector3(-96,0,40),new Vector3(-89,0,48),3);
                Fence(small,new Vector3(-41,0,-36),new Vector3(-28,0,-36),4);
                Fence(small,new Vector3(-24,0,-36),new Vector3(-6,0,-36),5);
                Fence(small,new Vector3(48,0,60),new Vector3(87,0,60),11);
                for (int i=1;i<path.Length-1;i++)
                {
                    var p=path[i];
                    var direction=(path[i+1]-path[i-1]).normalized;
                    var side=new Vector2(-direction.y,direction.x)*4.65f;
                    foreach (var v in new[]{p+side,p-side})
                    {
                        float y=Ground(v.x,v.y);
                        small.Box(Cream,v.x,y+.55f,v.y,.26f,1.10f,.26f);
                        small.Box(Dark,v.x,y+.94f,v.y,.27f,.24f,.27f);
                    }
                }
                Model("YardMarkingsAndFence","Parking markings and timber fencing",root,small);
            }

            private void MarketGarden(Transform root)
            {
                var soil=Tint("Market garden soil",Shoulder,new Color(.51f,.44f,.33f));
                var m=new Phase01SceneryMesh();
                m.Floor(soil,-10,-9,10,9,.03f);
                m.Floor(soil,-9,9,10,18,.03f);
                for(int row=0; row<8; row++)
                {
                    float x=-8.2f+row*2.35f;
                    var length=row<3 ? 15.4f : 23.7f;
                    var crest=row%3==0 ? paint(27) : paint(3);
                    for(int i=0;i<4;i++)
                    {
                        var a=-7.55f+i*length*.25f;
                        var b=a+length*.25f-.42f;
                        var z=(a+b)*.5f;
                        m.Box(Equipment,x,.10f,z,1.30f,.15f,b-a);
                        m.Section(crest,crest,new[] {XY(x-.59f,.16f),XY(x+.59f,.16f),XY(x+.45f,.40f),XY(x-.39f,.48f)},a,b);
                    }
                }
                m.Box(Equipment,-8.7f,.45f,-8.24f,.93f,.86f,.91f);
                m.Box(Equipment,-7.55f,.34f,-8.31f,.92f,.65f,.91f);
                Model("MarketGarden","Cultivated beds and harvest crates",root,m);
            }

            private void Fence(Phase01SceneryMesh m,Vector3 start,Vector3 end,int count)
            {
                Vector3 At(int n)
                {
                    var p=Vector3.Lerp(start,end,(float)n/count);
                    p.y=Ground(p.x,p.z);
                    return p;
                }
                for (int i=0;i<=count;i++)
                {
                    var p=At(i);
                    m.Box(Equipment,p.x,p.y+.72f,p.z,.23f,1.44f,.24f);
                    if(i==count)continue;
                    var q=At(i+1);
                    m.Beam(Equipment,p+Vector3.up*.90f,q+Vector3.up*.90f,.15f,.15f);
                    m.Beam(Equipment,p+Vector3.up*.44f,q+Vector3.up*.44f,.15f,.15f);
                }
            }
        }
    }
}
