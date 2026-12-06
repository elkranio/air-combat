using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace AirCombat
{
    internal static class ArchLifecycleProbe
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private const float Step = 1f/30f;

        internal static void ConvoyAndCargo(Mission02RouteTrial mission, Mission02CargoEvacuation evacuation)
        {
            var convoy=Read<object>(mission,"convoy");
            var sites=new[]{Read<object>(evacuation,"first"),Read<object>(evacuation,"second")};
            var targets=Read<PicketHealth[]>(convoy,"health");
            Require(targets.Length==6 && targets.All(t=>t.IsAlive),"Saved M02 convoy is incomplete.");
            var poses=targets.Select(t=>t.transform.position).ToArray();
            Call(convoy,"Tick",.75f);
            Require(targets.Select((t,i)=>Vector3.Distance(t.transform.position,poses[i])).All(d=>d>12f),"A convoy slot did not move.");
            Require(targets[2].ApplyDamage(targets[2].transform.position,100),"Picket damage rejected.");
            Vector3 survivor=targets[3].transform.position;
            Call(convoy,"Tick",.75f);
            Require(Read<int>(convoy,"AliveCount")==5 && Vector3.Distance(survivor,targets[3].transform.position)>12f,
                "Convoy did not preserve the moving survivor after slot 3 was destroyed.");

            Call(evacuation,"Tick",Step,48.95f);
            Require(State(sites[0])=="Waiting" && State(sites[1])=="Waiting","C1 or C2 dispatched prematurely.");
            Call(evacuation,"Tick",Step,49f);
            Require(State(sites[0])=="Inbound" && State(sites[1])=="Waiting","C1 dispatch boundary changed.");
            Call(evacuation,"Tick",Step,124f);
            Require(State(sites[1])=="Inbound","C2 dispatch boundary changed.");
            foreach(var site in sites)
            {
                var target=Read<DamageableTarget>(site,"cargoTarget");
                Require(target.ApplyDamage(target.transform.position,100) && Read<int>(target,"Hp")==0,
                    "A cargo target did not publish its loss.");
            }
            Require(Read<int>(evacuation,"DestroyedCargo")==2 && Read<bool>(evacuation,"Succeeded"),"Cargo optional outcome changed.");
            var oldSites=sites.Select(s=>Read<GameObject>(s,"root")).ToArray();
            mission.Restart();
            Require(oldSites.All(root=>!root.activeSelf) && Read<int>(evacuation,"DestroyedCargo")==0 &&
                Read<int>(Read<object>(mission,"convoy"),"AliveCount")==6,"M02 retry leaked convoy or cargo state.");
            Debug.Log("ARCH G02 M02: six convoy slots, one lost, C1/C2 dispatched at 49/124, two destroyed, retry clear.");
        }

        internal static void Station(M04ShipTrial mission,M04AirfieldLaunch launch,M04StationEvacuation station)
        {
            var actors=Read<Array>(station,"actors").Cast<object>().OrderBy(a=>Read<int>(a,"dispatchSlot")).ToArray();
            var lead=actors[0];
            var target=Read<M04TankTarget>(lead,"target");
            var entry=Read<M04StationEvacuation.Entry>(lead,"entry");
            Call(launch,"EnterFlight");
            Put(launch,"elapsed",89.8f); Call(station,"Tick",Step);
            Require(actors.All(a=>State(a)=="Waiting"),"M04 station started early.");
            Put(launch,"elapsed",90.65f); Call(station,"Tick",Step);
            Require(State(lead)=="Running" && entry.crew.gameObject.activeSelf &&
                actors.Skip(1).All(a=>State(a)=="Waiting"),"M04 station dispatch ordering changed.");
            Vector3 parked=entry.tank.position;
            Require(target.ApplyDamage(parked,1) && target.IsAlive,"M04 nonfatal tank hit changed.");
            Require(target.ApplyDamage(parked,2) && target.IsDestroyed,"M04 fatal tank hit changed.");
            Call(station,"Tick",Step);
            Require(State(lead)=="Returning" && entry.crew.gameObject.activeSelf &&
                !target.GetComponent<BoxCollider>().enabled,"M04 crew did not abort after its tank was destroyed.");
            Put(launch,"elapsed",92.4f); Call(station,"Tick",Step);
            Require(State(lead)=="Destroyed" && !entry.crew.gameObject.activeSelf && entry.tank.position==parked,
                "M04 crew did not return to cover or wreck moved.");
            Put(launch,"elapsed",700f); Call(station,"Tick",Step);
            Require(actors.Skip(1).All(a=>State(a)=="Escaped" && !Read<M04TankTarget>(a,"target").IsAlive),
                "M04 surviving tanks did not leave the map.");
            mission.Restart(); Call(launch,"RestartLaunch");
            Require(actors.All(a=>State(a)=="Waiting" && Read<M04TankTarget>(a,"target").IsAlive) &&
                !entry.crew.gameObject.activeSelf && target.GetComponent<BoxCollider>().enabled,
                "M04 station retry did not restore actors.");
            Debug.Log("ARCH G02 M04: longest route first at 90 s, wounded tank then wreck, runner abort, two escapes, retry clear.");
        }

        internal static void Operations(AirfieldOperationsTrial trial)
        {
            var units=Read<Array>(trial,"units").Cast<object>().ToArray();
            Require(units.Length==2 && units.All(u=>State(u,"phase")=="Parked"),"OPS parked aircraft did not bind.");
            Call(trial,"Scramble");
            for(int i=0;i<2700 && units.Any(u=>Read<float>(u,"liftOffAt")<0);i++) Call(trial,"Tick",1f/60f);
            float takeoffGap=Read<float>(units[1],"liftOffAt")-Read<float>(units[0],"liftOffAt");
            Require(takeoffGap>2f && takeoffGap<3f,"OPS departure gap changed.");
            Call(trial,"ToggleBurn",0);
            var alpha=Read<PlayerHitPoints>(units[0],"damage");
            var bravo=Read<PlayerHitPoints>(units[1],"damage");
            Require(alpha.Hp==1 && bravo.Hp==bravo.MaxHp,"OPS damage leaked across aircraft.");
            Call(trial,"SetPaused",true);
            Require(!alpha.enabled && !bravo.enabled,"OPS pause left damage emission enabled.");
            Call(trial,"SetPaused",false);
            Require(alpha.enabled && bravo.enabled,"OPS resume left damage emission disabled.");
            Call(trial,"RequestReturn");
            for(int i=0;i<12000 && Read<bool>(trial,"returnRequested");i++) Call(trial,"Tick",1f/60f);
            Require(State(units[0],"phase")=="Hangared" && State(units[1],"phase")=="Parked" &&
                !Read<bool>(units[0],"burning") && alpha.Hp==alpha.MaxHp,"OPS repair return did not clear the correct actor.");
            Call(trial,"ResetTrial");
            Require(units.All(u=>State(u,"phase")=="Parked" && ((IDictionary)Read<object>(
                Read<object>(u,"damageFx"),"targets")).Count==0),"OPS retry left registered damage effects.");
            Debug.Log($"ARCH G02 OPS: departure gap {takeoffGap:F3}s, Alpha repaired, Bravo parked, retry clear.");
        }

        private static string State(object instance,string name="state") => Read<object>(instance,name).ToString();
        private static T Read<T>(object instance,string name) =>
            (T)(instance.GetType().GetField(name,Flags)?.GetValue(instance) ?? instance.GetType().GetProperty(name,Flags)?.GetValue(instance));
        private static void Put(object instance,string name,object value) =>
            instance.GetType().GetField(name,Flags).SetValue(instance,value);
        private static void Call(object instance,string name,params object[] args) =>
            instance.GetType().GetMethod(name,Flags).Invoke(instance,args);
        private static void Require(bool good,string message)
        {
            if(!good) throw new InvalidOperationException(message);
        }
    }
}
