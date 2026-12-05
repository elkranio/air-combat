using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    // AS01: deterministic procedural crowd, no per-person GameObjects, rigs,
    // Animator, colliders or Update calls. Shared opaque URP Lit instancing.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class AirshowGrandstandCrowd : MonoBehaviour
    {
        [SerializeField] private Mesh partMesh;
        [SerializeField] private Material[] palette;
        [SerializeField, Range(0f,1f)] private float occupancy = .86f;
        [SerializeField, Range(0f,1f)] private float cheeringFraction = .36f;
        [SerializeField, Range(10f,40f)] private float poseRate = 24f;
        [SerializeField] private int seed = 517;
        public int SpectatorCount => people == null ? 0 : people.Length;
        // Palette contract: shirts 0..5, skin 6..8, trousers 9..10, hair/shoes 11.
        public const int PaletteSize = 12;
        private const int BatchLimit = 1023;
        private struct Person
        {
            internal Vector3 seat;
            internal float scale, yaw, phase, speed, mood;
            internal int shirt, skin, pants;
        }
        private Person[] people;
        private Matrix4x4[][] matrices;
        private int[] counts;
        private Renderer structure;
        private float nextPose;
        private Matrix4x4 previousRoot;
        private bool havePose;

        public void Configure(Mesh sharedPart, Material[] sharedPalette)
        {
            partMesh = sharedPart; palette = sharedPalette;
        }

        private void OnEnable()
        {
            structure = GetComponent<Renderer>();
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            if (!SystemInfo.supportsInstancing || !partMesh || palette == null || palette.Length != PaletteSize)
            { Debug.LogWarning("AS01: crowd instancing unavailable or assets not assigned; stand remains visible.", this); return; }
            foreach (var m in palette)
                if (!m || !m.enableInstancing) { Debug.LogWarning("AS01: invalid crowd palette.",this); return; }
            var random = new System.Random(seed);
            float rand() => (float)random.NextDouble();
            var list = new System.Collections.Generic.List<Person>();
            for (int row = 0; row < AirshowGrandstandGeometry.Rows; row++)
                for (int bank = 0; bank < AirshowGrandstandGeometry.Banks; bank++)
                    for (int s = 0; s < AirshowGrandstandGeometry.SeatsPerBank; s++)
                    {
                        if (rand() > occupancy) continue;
                        var seat = AirshowGrandstandGeometry.Seat(row,bank,s);
                        seat.x += (rand()-.5f)*.24f; seat.z -= .34f + rand()*.10f;
                        list.Add(new Person { seat=seat, scale=.88f+rand()*.23f, yaw=(rand()-.5f)*22f,
                            phase=rand()*6.283185f, speed=.7f+rand()*.65f, mood=rand(),
                            shirt=random.Next(0,6), skin=random.Next(6,9), pants=random.Next(9,11) });
                    }
            people=list.ToArray(); counts=new int[PaletteSize]; matrices=new Matrix4x4[PaletteSize][];
            // At most 14 parts per spectator; allocate only once, then chunk into API-sized batches.
            int capacity=Mathf.Max(1, people.Length*14);
            for (int i=0;i<PaletteSize;i++) matrices[i]=new Matrix4x4[capacity];
            drawBuffer=new Matrix4x4[BatchLimit]; havePose=false;
        }
        private Matrix4x4[] drawBuffer;

        private void LateUpdate()
        {
            if (people == null || people.Length == 0 || !structure || !structure.isVisible) { havePose=false; return; }
            float now = Time.time;
            Matrix4x4 root = transform.localToWorldMatrix;
            if (!havePose || now >= nextPose || previousRoot != root)
            {
                Array.Clear(counts,0,counts.Length);
                foreach (var p in people) Pose(p,now,root);
                nextPose=now+1f/Mathf.Max(10f,poseRate); previousRoot=root; havePose=true;
            }
            for (int i=0;i<PaletteSize;i++)
                for (int offset=0;offset<counts[i];offset+=BatchLimit)
                {
                    int count=Mathf.Min(BatchLimit,counts[i]-offset);
                    // No per-frame allocations. Individual parts have no shadow casters.
                    Matrix4x4[] batch=matrices[i];
                    if (offset>0) { Array.Copy(batch,offset,drawBuffer,0,count); batch=drawBuffer; }
                    Graphics.DrawMeshInstanced(partMesh,0,palette[i],batch,count,null,
                        ShadowCastingMode.Off,true,gameObject.layer,null,LightProbeUsage.Off,null);
                }
        }

        private void Part(Matrix4x4 parent,int mat,Vector3 position,Vector3 size,Quaternion rotation=default)
        {
            if(rotation.x==0f && rotation.y==0f && rotation.z==0f && rotation.w==0f) rotation=Quaternion.identity;
            matrices[mat][counts[mat]++]=parent*Matrix4x4.TRS(position,rotation,size);
        }
        private void Limb(Matrix4x4 parent,int mat,Vector3 a,Vector3 b,float width,float depth)
        {
            Vector3 d=b-a;
            Part(parent,mat,(a+b)*.5f,new Vector3(width,d.magnitude,depth),Quaternion.FromToRotation(Vector3.up,d.normalized));
        }
        private void Pose(Person p,float time,Matrix4x4 world)
        {
            float phase=time*p.speed+p.phase;
            // Independent, slow cycles: groups cheer briefly, others sit, track the show or stand.
            float cheerAmount=p.mood<cheeringFraction ? Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(-.25f,.28f,Mathf.Sin(phase*.74f+p.phase))) : 0f;
            bool cheer=cheerAmount>.05f;
            float standing=p.mood>.91f ? 1f : cheerAmount;
            float sway=Mathf.Sin(phase*1.35f)* (cheer?4f:1.6f);
            Matrix4x4 body=world*Matrix4x4.TRS(p.seat+Vector3.forward*(standing*.68f),Quaternion.Euler(0,p.yaw+sway,0),Vector3.one*p.scale);
            float hip=Mathf.Lerp(.47f,1.02f,standing);
            float bob=cheer?.035f*Mathf.Sin(phase*4f):.012f*Mathf.Sin(phase*2f);
            float chest=hip+.52f+bob;
            Part(body,p.shirt,new Vector3(0,chest,0),new Vector3(.66f,.73f,.38f),Quaternion.Euler(Mathf.Lerp(5f,0f,standing),0,sway*.45f));
            Part(body,p.pants,new Vector3(0,hip+.13f,0),new Vector3(.54f,.30f,.38f));
            Part(body,p.skin,new Vector3(0,chest+.61f,.03f),new Vector3(.40f,.48f,.39f),Quaternion.Euler(-8f,Mathf.Sin(phase*.9f)*15f,0));
            Part(body,11,new Vector3(0,chest+.80f,-.025f),new Vector3(.41f,.15f,.40f));
            for (int side=-1;side<=1;side+=2)
            {
                float x=side*.19f;
                Vector3 thigh=new Vector3(x,hip+.04f,0);
                Vector3 knee=Vector3.Lerp(new Vector3(x,.44f,.55f),new Vector3(x,.52f,.035f),standing);
                Vector3 ankle=new Vector3(x,.13f,Mathf.Lerp(.62f,.04f,standing));
                Limb(body,p.pants,thigh,knee,.23f,.25f);
                Limb(body,p.pants,knee,ankle,.19f,.20f);
                // Shoe is the dark end of the lower limb, keeping silhouettes legible.
                Part(body,11,new Vector3(x,.095f,ankle.z+.09f),new Vector3(.22f,.19f,.35f));
                Vector3 shoulder=new Vector3(side*.35f,chest+.23f,0);
                bool clap=cheer && p.mood<cheeringFraction*.32f;
                bool wave=cheer && !clap && (side==1 || p.mood<cheeringFraction*.68f);
                Vector3 restElbow=shoulder+new Vector3(side*.12f,-.29f,.08f);
                Vector3 restHand=restElbow+new Vector3(-side*.04f,-.20f,Mathf.Lerp(.33f,.10f,standing));
                Vector3 elbow=restElbow,hand=restHand;
                if(wave)
                {
                    elbow=shoulder+new Vector3(side*.30f,.34f,.09f);
                    hand=elbow+new Vector3(side*.17f*Mathf.Sin(phase*5.2f),.34f,.10f*Mathf.Cos(phase*5.2f));
                }
                else if(clap)
                {
                    elbow=shoulder+new Vector3(side*.12f,-.24f,.30f);
                    hand=new Vector3(side*(.10f+.12f*Mathf.Abs(Mathf.Sin(phase*4f))),chest+.12f,.48f);
                }
                elbow=Vector3.Lerp(restElbow,elbow,cheerAmount);
                hand=Vector3.Lerp(restHand,hand,cheerAmount);
                Limb(body,p.shirt,shoulder,elbow,.22f,.22f);
                Limb(body,p.skin,elbow,hand,.15f,.16f);
            }
        }
        private void OnDisable() { people=null; matrices=null; counts=null; drawBuffer=null; havePose=false; }
    }
}
