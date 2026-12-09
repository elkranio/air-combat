using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace M01GeographyStudy02
{
    public static partial class SectorNatureAuthoring
    {
        private const string KitFolder="Assets/Experiments/M01StoneKit/";
        private const string KitReview=KitFolder+"StoneKit_Review.unity";
        private const string KitRoot="Stone kit / review only";
        private sealed class Shape
        {
            public readonly string Name;
            public readonly Vector3[] Vertices;
            public readonly int[] Faces;
            public Shape(string name,Vector3[] vertices,int[] faces) { Name=name; Vertices=vertices; Faces=faces; }
        }
        private static Shape[] StoneShapes()=>new[] {
            new Shape("StoneCluster", new Vector3[] {
                new Vector3(-0.78749f,-0.72000f,0.42235f),
                new Vector3(-2.12647f,-0.72000f,1.10341f),
                new Vector3(-3.51901f,-0.72000f,0.05161f),
                new Vector3(-3.80512f,-0.72000f,-1.33449f),
                new Vector3(-2.25783f,-0.72000f,-1.58230f),
                new Vector3(-0.75829f,-0.72000f,-0.89362f),
                new Vector3(-0.51620f,0.98800f,0.68060f),
                new Vector3(-2.23283f,1.27920f,1.55375f),
                new Vector3(-4.01815f,0.89700f,0.20529f),
                new Vector3(-4.38496f,1.09720f,-1.57177f),
                new Vector3(-2.40124f,0.76960f,-1.88947f),
                new Vector3(-0.47876f,1.13360f,-1.00655f),
                new Vector3(-0.76763f,2.60000f,0.20081f),
                new Vector3(-1.81380f,3.01600f,0.75353f),
                new Vector3(-2.87193f,2.47000f,-0.10005f),
                new Vector3(-3.17627f,2.75600f,-1.20149f),
                new Vector3(-1.91573f,2.28800f,-1.33065f),
                new Vector3(-0.70854f,2.80800f,-0.84077f),
                new Vector3(3.04079f,-0.72000f,0.31422f),
                new Vector3(2.39233f,-0.72000f,1.14570f),
                new Vector3(1.33959f,-0.72000f,1.74986f),
                new Vector3(0.44716f,-0.72000f,1.25632f),
                new Vector3(0.44347f,-0.72000f,0.42054f),
                new Vector3(1.20919f,-0.72000f,-0.37845f),
                new Vector3(2.34939f,-0.72000f,-0.30231f),
                new Vector3(3.38390f,0.72625f,0.31252f),
                new Vector3(2.55255f,0.54250f,1.37851f),
                new Vector3(1.20288f,0.78750f,2.15307f),
                new Vector3(0.05874f,0.66500f,1.52032f),
                new Vector3(0.05400f,0.82425f,0.44882f),
                new Vector3(1.03570f,0.61600f,-0.57553f),
                new Vector3(2.49750f,0.70175f,-0.47791f),
                new Vector3(2.94072f,1.83750f,0.17988f),
                new Vector3(2.38253f,1.57500f,0.82861f),
                new Vector3(1.57142f,1.92500f,1.31433f),
                new Vector3(0.86293f,1.75000f,0.93071f),
                new Vector3(0.89664f,1.97750f,0.27444f),
                new Vector3(1.45896f,1.68000f,-0.38292f),
                new Vector3(2.33871f,1.80250f,-0.26662f),
                new Vector3(1.52754f,-0.72000f,-1.44726f),
                new Vector3(0.68967f,-0.72000f,-1.43311f),
                new Vector3(0.34227f,-0.72000f,-2.21812f),
                new Vector3(0.85221f,-0.72000f,-2.64728f),
                new Vector3(1.50555f,-0.72000f,-2.14583f),
                new Vector3(1.61940f,0.32300f,-1.29524f),
                new Vector3(0.54521f,0.39440f,-1.27709f),
                new Vector3(0.09982f,0.28730f,-2.28352f),
                new Vector3(0.75359f,0.37060f,-2.83372f),
                new Vector3(1.59120f,0.26945f,-2.19084f),
                new Vector3(1.57119f,0.85000f,-1.53117f),
                new Vector3(0.91063f,0.95200f,-1.55356f),
                new Vector3(0.61075f,0.79900f,-2.15588f),
                new Vector3(1.03093f,0.91800f,-2.47271f),
                new Vector3(1.54264f,0.77350f,-2.09427f),
            }, new int[] {
                0,6,1,0,1,6,7,0,1,8,2,0,1,7,8,0,2,8,3,0,3,8,9,0,
                3,10,4,0,3,9,10,0,4,10,5,0,5,10,11,0,5,6,0,0,5,11,6,0,
                6,12,7,0,7,12,13,0,7,14,8,0,7,13,14,0,8,14,9,0,9,14,15,0,
                9,16,10,0,9,15,16,0,10,16,11,0,11,16,17,0,11,12,6,0,11,17,12,0,
                0,1,2,0,12,14,13,0,0,2,3,0,12,15,14,0,0,3,4,0,12,16,15,0,
                0,4,5,0,12,17,16,0,18,26,19,1,18,25,26,1,19,26,20,1,20,26,27,1,
                20,28,21,1,20,27,28,1,21,28,22,1,22,28,29,1,22,30,23,1,22,29,30,1,
                23,30,24,1,24,30,31,1,24,25,18,1,24,31,25,1,25,33,26,1,25,32,33,1,
                26,33,27,1,27,33,34,1,27,35,28,1,27,34,35,1,28,35,29,1,29,35,36,1,
                29,37,30,1,29,36,37,1,30,37,31,1,31,37,38,1,31,32,25,1,31,38,32,1,
                18,19,20,1,32,34,33,1,18,20,21,1,32,35,34,1,18,21,22,1,32,36,35,1,
                18,22,23,1,32,37,36,1,18,23,24,1,32,38,37,1,39,44,40,0,40,44,45,0,
                40,46,41,0,40,45,46,0,41,46,42,0,42,46,47,0,42,48,43,0,42,47,48,0,
                43,48,39,0,39,48,44,0,44,49,45,0,45,49,50,0,45,51,46,0,45,50,51,0,
                46,51,47,0,47,51,52,0,47,53,48,0,47,52,53,0,48,53,44,0,44,53,49,0,
                39,40,41,0,49,51,50,0,39,41,42,0,49,52,51,0,39,42,43,0,49,53,52,0,
            }),
            new Shape("CliffScree", new Vector3[] {
                new Vector3(-2.07901f,-0.72000f,1.57714f),
                new Vector3(-3.11800f,-0.72000f,1.58716f),
                new Vector3(-4.25408f,-0.72000f,1.04514f),
                new Vector3(-4.07438f,-0.72000f,0.37183f),
                new Vector3(-3.29176f,-0.72000f,0.13103f),
                new Vector3(-2.30966f,-0.72000f,0.77741f),
                new Vector3(-1.84822f,0.60320f,1.77024f),
                new Vector3(-3.18027f,0.46670f,1.78308f),
                new Vector3(-4.63678f,0.56680f,1.08818f),
                new Vector3(-4.40639f,0.41210f,0.22497f),
                new Vector3(-3.40303f,0.54860f,-0.08374f),
                new Vector3(-2.14393f,0.47580f,0.74494f),
                new Vector3(-2.09736f,1.45600f,1.44127f),
                new Vector3(-2.91627f,1.26100f,1.43428f),
                new Vector3(-3.83150f,1.40400f,1.02611f),
                new Vector3(-3.63558f,1.18300f,0.51210f),
                new Vector3(-3.05345f,1.37800f,0.28465f),
                new Vector3(-2.30251f,1.27400f,0.81558f),
                new Vector3(0.00961f,-0.72000f,1.17344f),
                new Vector3(-0.97655f,-0.72000f,1.09018f),
                new Vector3(-1.51035f,-0.72000f,0.18118f),
                new Vector3(-0.97657f,-0.72000f,-0.23315f),
                new Vector3(-0.12666f,-0.72000f,0.39843f),
                new Vector3(0.14198f,0.34200f,1.35238f),
                new Vector3(-1.12233f,0.41760f,1.24564f),
                new Vector3(-1.80668f,0.30420f,0.08025f),
                new Vector3(-1.12235f,0.39240f,-0.45094f),
                new Vector3(-0.03272f,0.28530f,0.35878f),
                new Vector3(0.04785f,0.90000f,1.08581f),
                new Vector3(-0.73492f,1.00800f,0.98308f),
                new Vector3(-1.18380f,0.84600f,0.28169f),
                new Vector3(-0.73817f,0.97200f,-0.01903f),
                new Vector3(-0.07475f,0.81900f,0.45982f),
                new Vector3(2.80952f,-0.72000f,-0.34094f),
                new Vector3(1.96205f,-0.72000f,-0.26326f),
                new Vector3(1.23099f,-0.72000f,-0.75132f),
                new Vector3(1.50708f,-0.72000f,-1.24620f),
                new Vector3(2.44522f,-0.72000f,-0.92042f),
                new Vector3(2.98097f,0.28560f,-0.23207f),
                new Vector3(1.89446f,0.24640f,-0.13248f),
                new Vector3(0.95721f,0.32480f,-0.75820f),
                new Vector3(1.31118f,0.22190f,-1.39266f),
                new Vector3(2.51392f,0.28070f,-0.97500f),
                new Vector3(2.76241f,0.72800f,-0.43812f),
                new Vector3(2.11833f,0.67200f,-0.36334f),
                new Vector3(1.54649f,0.78400f,-0.75060f),
                new Vector3(1.76994f,0.63700f,-1.12990f),
                new Vector3(2.50765f,0.72100f,-0.88824f),
                new Vector3(-1.62451f,-0.72000f,-1.14668f),
                new Vector3(-2.02684f,-0.72000f,-1.32419f),
                new Vector3(-2.38469f,-0.72000f,-1.68825f),
                new Vector3(-2.28979f,-0.72000f,-2.09922f),
                new Vector3(-1.95923f,-0.72000f,-2.18576f),
                new Vector3(-1.55655f,-0.72000f,-1.95754f),
                new Vector3(-1.45825f,-0.72000f,-1.48890f),
                new Vector3(-1.58518f,0.22825f,-1.00816f),
                new Vector3(-2.10098f,0.17050f,-1.23574f),
                new Vector3(-2.55977f,0.24750f,-1.70248f),
                new Vector3(-2.43809f,0.20900f,-2.22936f),
                new Vector3(-2.01430f,0.25905f,-2.34031f),
                new Vector3(-1.49805f,0.19360f,-2.04773f),
                new Vector3(-1.37203f,0.22055f,-1.44690f),
                new Vector3(-1.58258f,0.57750f,-1.20081f),
                new Vector3(-1.90237f,0.49500f,-1.36042f),
                new Vector3(-2.18610f,0.60500f,-1.63886f),
                new Vector3(-2.11400f,0.55000f,-1.96428f),
                new Vector3(-1.85031f,0.62150f,-2.01744f),
                new Vector3(-1.52664f,0.52800f,-1.85704f),
                new Vector3(-1.47359f,0.56650f,-1.48958f),
                new Vector3(4.18246f,-0.72000f,-1.58334f),
                new Vector3(3.80416f,-0.72000f,-1.37648f),
                new Vector3(3.44415f,-0.72000f,-1.63838f),
                new Vector3(3.56636f,-0.72000f,-1.94916f),
                new Vector3(3.99299f,-0.72000f,-1.88517f),
                new Vector3(4.26339f,0.12160f,-1.53851f),
                new Vector3(3.77839f,0.14848f,-1.27330f),
                new Vector3(3.31683f,0.10816f,-1.60907f),
                new Vector3(3.47351f,0.13952f,-2.00750f),
                new Vector3(4.02047f,0.10144f,-1.92547f),
                new Vector3(4.18080f,0.32000f,-1.63068f),
                new Vector3(3.87394f,0.35840f,-1.48234f),
                new Vector3(3.58252f,0.30080f,-1.67531f),
                new Vector3(3.69267f,0.34560f,-1.91521f),
                new Vector3(4.02314f,0.29120f,-1.87139f),
                new Vector3(0.72500f,-0.72000f,-2.92524f),
                new Vector3(0.35550f,-0.72000f,-2.54871f),
                new Vector3(-0.18365f,-0.72000f,-2.52424f),
                new Vector3(-0.24975f,-0.72000f,-2.90098f),
                new Vector3(0.32279f,-0.72000f,-3.09500f),
                new Vector3(0.84922f,0.16320f,-2.93401f),
                new Vector3(0.37551f,0.14080f,-2.45127f),
                new Vector3(-0.31572f,0.18560f,-2.41990f),
                new Vector3(-0.40046f,0.12680f,-2.90290f),
                new Vector3(0.33357f,0.16040f,-3.15164f),
                new Vector3(0.66415f,0.41600f,-2.95923f),
                new Vector3(0.38959f,0.38400f,-2.66455f),
                new Vector3(-0.03433f,0.44800f,-2.64837f),
                new Vector3(-0.07940f,0.36400f,-2.94180f),
                new Vector3(0.36506f,0.41200f,-3.10223f),
            }, new int[] {
                0,7,1,0,0,6,7,0,1,7,2,0,2,7,8,0,2,9,3,0,2,8,9,0,
                3,9,4,0,4,9,10,0,4,11,5,0,4,10,11,0,5,11,0,0,0,11,6,0,
                6,13,7,0,6,12,13,0,7,13,8,0,8,13,14,0,8,15,9,0,8,14,15,0,
                9,15,10,0,10,15,16,0,10,17,11,0,10,16,17,0,11,17,6,0,6,17,12,0,
                0,1,2,0,12,14,13,0,0,2,3,0,12,15,14,0,0,3,4,0,12,16,15,0,
                0,4,5,0,12,17,16,0,18,23,19,1,19,23,24,1,19,25,20,1,19,24,25,1,
                20,25,21,1,21,25,26,1,21,27,22,1,21,26,27,1,22,27,18,1,18,27,23,1,
                23,28,24,1,24,28,29,1,24,30,25,1,24,29,30,1,25,30,26,1,26,30,31,1,
                26,32,27,1,26,31,32,1,27,32,23,1,23,32,28,1,18,19,20,1,28,30,29,1,
                18,20,21,1,28,31,30,1,18,21,22,1,28,32,31,1,33,38,34,0,34,38,39,0,
                34,40,35,0,34,39,40,0,35,40,36,0,36,40,41,0,36,42,37,0,36,41,42,0,
                37,42,33,0,33,42,38,0,38,43,39,0,39,43,44,0,39,45,40,0,39,44,45,0,
                40,45,41,0,41,45,46,0,41,47,42,0,41,46,47,0,42,47,38,0,38,47,43,0,
                33,34,35,0,43,45,44,0,33,35,36,0,43,46,45,0,33,36,37,0,43,47,46,0,
                48,56,49,1,48,55,56,1,49,56,50,1,50,56,57,1,50,58,51,1,50,57,58,1,
                51,58,52,1,52,58,59,1,52,60,53,1,52,59,60,1,53,60,54,1,54,60,61,1,
                54,55,48,1,54,61,55,1,55,63,56,1,55,62,63,1,56,63,57,1,57,63,64,1,
                57,65,58,1,57,64,65,1,58,65,59,1,59,65,66,1,59,67,60,1,59,66,67,1,
                60,67,61,1,61,67,68,1,61,62,55,1,61,68,62,1,48,49,50,1,62,64,63,1,
                48,50,51,1,62,65,64,1,48,51,52,1,62,66,65,1,48,52,53,1,62,67,66,1,
                48,53,54,1,62,68,67,1,69,74,70,0,70,74,75,0,70,76,71,0,70,75,76,0,
                71,76,72,0,72,76,77,0,72,78,73,0,72,77,78,0,73,78,69,0,69,78,74,0,
                74,79,75,0,75,79,80,0,75,81,76,0,75,80,81,0,76,81,77,0,77,81,82,0,
                77,83,78,0,77,82,83,0,78,83,74,0,74,83,79,0,69,70,71,0,79,81,80,0,
                69,71,72,0,79,82,81,0,69,72,73,0,79,83,82,0,84,89,85,1,85,89,90,1,
                85,91,86,1,85,90,91,1,86,91,87,1,87,91,92,1,87,93,88,1,87,92,93,1,
                88,93,84,1,84,93,89,1,89,94,90,1,90,94,95,1,90,96,91,1,90,95,96,1,
                91,96,92,1,92,96,97,1,92,98,93,1,92,97,98,1,93,98,89,1,89,98,94,1,
                84,85,86,1,94,96,95,1,84,86,87,1,94,97,96,1,84,87,88,1,94,98,97,1,
            }),
            new Shape("MossyPair", new Vector3[] {
                new Vector3(-0.21511f,-0.72000f,-0.34048f),
                new Vector3(-0.77925f,-0.72000f,0.65109f),
                new Vector3(-1.80563f,-0.72000f,1.41917f),
                new Vector3(-2.82476f,-0.72000f,0.93515f),
                new Vector3(-2.95253f,-0.72000f,-0.00790f),
                new Vector3(-2.25927f,-0.72000f,-0.97240f),
                new Vector3(-1.03936f,-0.72000f,-0.97978f),
                new Vector3(0.14834f,0.72625f,-0.37049f),
                new Vector3(-0.57492f,0.54250f,0.90076f),
                new Vector3(-1.89079f,0.78750f,1.88548f),
                new Vector3(-3.19736f,0.66500f,1.26493f),
                new Vector3(-3.36117f,0.82425f,0.05589f),
                new Vector3(-2.47238f,0.61600f,-1.18065f),
                new Vector3(-0.90839f,0.70175f,-1.19011f),
                new Vector3(-0.34109f,1.83750f,-0.48393f),
                new Vector3(-0.83663f,1.57500f,0.29399f),
                new Vector3(-1.62444f,1.92500f,0.90861f),
                new Vector3(-2.43229f,1.75000f,0.53361f),
                new Vector3(-2.49381f,1.97750f,-0.20990f),
                new Vector3(-1.99517f,1.68000f,-0.99790f),
                new Vector3(-1.04539f,1.80250f,-0.93863f),
                new Vector3(2.17224f,-0.72000f,1.31959f),
                new Vector3(1.22394f,-0.72000f,1.48219f),
                new Vector3(0.66966f,-0.72000f,0.57624f),
                new Vector3(0.84291f,-0.72000f,-0.32453f),
                new Vector3(1.80641f,-0.72000f,-0.18308f),
                new Vector3(2.51223f,-0.72000f,0.52132f),
                new Vector3(2.26713f,0.41800f,1.52866f),
                new Vector3(1.05137f,0.54120f,1.73713f),
                new Vector3(0.34075f,0.37950f,0.57565f),
                new Vector3(0.56287f,0.46420f,-0.57919f),
                new Vector3(1.79813f,0.32560f,-0.39784f),
                new Vector3(2.70302f,0.47960f,0.50524f),
                new Vector3(2.23819f,1.10000f,1.18803f),
                new Vector3(1.49222f,1.27600f,1.32766f),
                new Vector3(1.08438f,1.04500f,0.60605f),
                new Vector3(1.17714f,1.16600f,-0.12430f),
                new Vector3(1.94423f,0.96800f,0.03535f),
                new Vector3(2.52828f,1.18800f,0.56302f),
                new Vector3(1.18544f,-0.72000f,-1.45439f),
                new Vector3(0.59479f,-0.72000f,-1.17997f),
                new Vector3(0.04918f,-0.72000f,-1.58494f),
                new Vector3(0.24876f,-0.72000f,-2.02779f),
                new Vector3(0.90418f,-0.72000f,-1.90562f),
                new Vector3(1.30858f,0.20900f,-1.38374f),
                new Vector3(0.55134f,0.25520f,-1.03193f),
                new Vector3(-0.14815f,0.18590f,-1.55111f),
                new Vector3(0.10771f,0.23980f,-2.11887f),
                new Vector3(0.94800f,0.17435f,-1.96225f),
                new Vector3(1.18458f,0.55000f,-1.52323f),
                new Vector3(0.70617f,0.61600f,-1.32890f),
                new Vector3(0.26383f,0.51700f,-1.62907f),
                new Vector3(0.44226f,0.59400f,-1.96984f),
                new Vector3(0.95017f,0.50050f,-1.88354f),
            }, new int[] {
                0,8,1,0,0,7,8,0,1,8,2,0,2,8,9,0,2,10,3,0,2,9,10,0,
                3,10,4,0,4,10,11,0,4,12,5,0,4,11,12,0,5,12,6,0,6,12,13,0,
                6,7,0,0,6,13,7,0,7,15,8,0,7,14,15,0,8,15,9,0,9,15,16,0,
                9,17,10,0,9,16,17,0,10,17,11,0,11,17,18,0,11,19,12,0,11,18,19,0,
                12,19,13,0,13,19,20,0,13,14,7,0,13,20,14,0,0,1,2,0,14,16,15,2,
                0,2,3,0,14,17,16,2,0,3,4,0,14,18,17,2,0,4,5,0,14,19,18,2,
                0,5,6,0,14,20,19,2,21,27,22,1,22,27,28,1,22,29,23,1,22,28,29,1,
                23,29,24,1,24,29,30,1,24,31,25,1,24,30,31,1,25,31,26,1,26,31,32,1,
                26,27,21,1,26,32,27,1,27,33,28,1,28,33,34,1,28,35,29,1,28,34,35,1,
                29,35,30,1,30,35,36,1,30,37,31,1,30,36,37,1,31,37,32,1,32,37,38,1,
                32,33,27,1,32,38,33,1,21,22,23,1,33,35,34,2,21,23,24,1,33,36,35,2,
                21,24,25,1,33,37,36,2,21,25,26,1,33,38,37,2,39,44,40,0,40,44,45,0,
                40,46,41,0,40,45,46,0,41,46,42,0,42,46,47,0,42,48,43,0,42,47,48,0,
                43,48,39,0,39,48,44,0,44,49,45,0,45,49,50,0,45,51,46,0,45,50,51,0,
                46,51,47,0,47,51,52,0,47,53,48,0,47,52,53,0,48,53,44,0,44,53,49,0,
                39,40,41,0,49,51,50,0,39,41,42,0,49,52,51,0,39,42,43,0,49,53,52,0,
            }),
            new Shape("FlatSlabs", new Vector3[] {
                new Vector3(-0.08379f,-0.72000f,1.45535f),
                new Vector3(-2.02977f,-0.72000f,1.31216f),
                new Vector3(-3.65382f,-0.72000f,0.07588f),
                new Vector3(-2.97366f,-0.72000f,-0.81884f),
                new Vector3(-0.86000f,-0.72000f,0.16515f),
                new Vector3(0.29763f,0.38760f,1.73408f),
                new Vector3(-2.19722f,0.33440f,1.55049f),
                new Vector3(-4.27933f,0.44080f,-0.03448f),
                new Vector3(-3.40733f,0.30115f,-1.18156f),
                new Vector3(-0.69752f,0.38095f,0.07997f),
                new Vector3(-0.18198f,0.98800f,1.24391f),
                new Vector3(-1.66248f,0.91200f,1.16665f),
                new Vector3(-2.93229f,1.06400f,0.18860f),
                new Vector3(-2.38390f,0.86450f,-0.49298f),
                new Vector3(-0.72038f,0.97850f,0.25169f),
                new Vector3(3.29242f,-0.72000f,-0.10447f),
                new Vector3(2.02276f,-0.72000f,0.02224f),
                new Vector3(0.49576f,-0.72000f,-0.42779f),
                new Vector3(0.54691f,-0.72000f,-1.16451f),
                new Vector3(1.44477f,-0.72000f,-1.50822f),
                new Vector3(2.80941f,-0.72000f,-0.92992f),
                new Vector3(3.62344f,0.28768f,0.07528f),
                new Vector3(1.99566f,0.22258f,0.23773f),
                new Vector3(0.03797f,0.27032f,-0.33923f),
                new Vector3(0.10355f,0.19654f,-1.28375f),
                new Vector3(1.25466f,0.26164f,-1.72440f),
                new Vector3(3.00419f,0.22692f,-0.98299f),
                new Vector3(3.23587f,0.69440f,-0.24704f),
                new Vector3(2.23142f,0.60140f,-0.16301f),
                new Vector3(1.00840f,0.66960f,-0.49524f),
                new Vector3(1.11937f,0.56420f,-1.06422f),
                new Vector3(1.77510f,0.65720f,-1.37133f),
                new Vector3(2.82774f,0.60760f,-0.89009f),
                new Vector3(0.33752f,-0.72000f,-1.22324f),
                new Vector3(-0.44434f,-0.72000f,-1.24729f),
                new Vector3(-0.97304f,-0.72000f,-1.90728f),
                new Vector3(-0.60595f,-0.72000f,-2.23829f),
                new Vector3(0.13624f,-0.72000f,-1.79833f),
                new Vector3(0.46295f,0.14440f,-1.09438f),
                new Vector3(-0.53942f,0.17632f,-1.12521f),
                new Vector3(-1.21725f,0.12844f,-1.97135f),
                new Vector3(-0.74662f,0.16568f,-2.39572f),
                new Vector3(0.20491f,0.12046f,-1.83167f),
                new Vector3(0.35674f,0.38000f,-1.29035f),
                new Vector3(-0.26833f,0.42560f,-1.33688f),
                new Vector3(-0.70524f,0.35720f,-1.84469f),
                new Vector3(-0.39325f,0.41040f,-2.08720f),
                new Vector3(0.18436f,0.34580f,-1.75437f),
            }, new int[] {
                0,5,1,0,1,5,6,0,1,7,2,0,1,6,7,0,2,7,3,0,3,7,8,0,
                3,9,4,0,3,8,9,0,4,9,0,0,0,9,5,0,5,10,6,0,6,10,11,0,
                6,12,7,0,6,11,12,0,7,12,8,0,8,12,13,0,8,14,9,0,8,13,14,0,
                9,14,5,0,5,14,10,0,0,1,2,0,10,12,11,0,0,2,3,0,10,13,12,0,
                0,3,4,0,10,14,13,0,15,22,16,1,15,21,22,1,16,22,17,1,17,22,23,1,
                17,24,18,1,17,23,24,1,18,24,19,1,19,24,25,1,19,26,20,1,19,25,26,1,
                20,26,15,1,15,26,21,1,21,28,22,1,21,27,28,1,22,28,23,1,23,28,29,1,
                23,30,24,1,23,29,30,1,24,30,25,1,25,30,31,1,25,32,26,1,25,31,32,1,
                26,32,21,1,21,32,27,1,15,16,17,1,27,29,28,1,15,17,18,1,27,30,29,1,
                15,18,19,1,27,31,30,1,15,19,20,1,27,32,31,1,33,38,34,0,34,38,39,0,
                34,40,35,0,34,39,40,0,35,40,36,0,36,40,41,0,36,42,37,0,36,41,42,0,
                37,42,33,0,33,42,38,0,38,43,39,0,39,43,44,0,39,45,40,0,39,44,45,0,
                40,45,41,0,41,45,46,0,41,47,42,0,41,46,47,0,42,47,38,0,38,47,43,0,
                33,34,35,0,43,45,44,0,33,35,36,0,43,46,45,0,33,36,37,0,43,47,46,0,
            }),
        };

        [MenuItem("Air Combat/Authoring/M01 Landscape Working/Build stone kit review")]
        public static void BuildStoneKitReview()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
               SceneManager.sceneCount!=1 || SceneManager.GetActiveScene().isDirty ||
               string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
                throw new InvalidOperationException("Use one saved scene in Edit Mode after compilation.");
            // F is a read-only input for this review. No F mesh or scene is changed here.
            if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)) throw new IOException(ScenePath);
            foreach(var folder in new[]{KitFolder,KitFolder+"Meshes",KitFolder+"Materials",KitFolder+"Prefabs"})
                Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            var baseStone=AssetDatabase.LoadAssetAtPath<Material>(Palette+"/028_Stone__VISUAL02_.mat");
            if(!baseStone) throw new IOException("Locked Stone material missing.");
            var palette=new[]{KitMaterial(baseStone,"WarmStone",new Color(.49f,.455f,.395f,1)),
                KitMaterial(baseStone,"WeatheredStone",new Color(.54f,.50f,.43f,1)),
                KitMaterial(baseStone,"Moss",new Color(.405f,.49f,.31f,1))};
            var shapes=StoneShapes();
            var prefabs=new List<GameObject>();
            foreach(var shape in shapes)
            {
                var vertices=new List<Vector3>(); var normals=new List<Vector3>();
                var sub=new SortedDictionary<int,List<int>>();
                for(int i=0;i<shape.Faces.Length;i+=4)
                {
                    var a=shape.Vertices[shape.Faces[i]]; var b=shape.Vertices[shape.Faces[i+1]];
                    var c=shape.Vertices[shape.Faces[i+2]]; int slot=shape.Faces[i+3];
                    var n=Vector3.Cross(b-a,c-a).normalized;
                    if(!sub.TryGetValue(slot,out var t)) sub.Add(slot,t=new List<int>());
                    t.Add(vertices.Count);t.Add(vertices.Count+1);t.Add(vertices.Count+2);
                    vertices.Add(a);vertices.Add(b);vertices.Add(c);normals.Add(n);normals.Add(n);normals.Add(n);
                }
                var mesh=new Mesh{name=shape.Name};mesh.SetVertices(vertices);mesh.SetNormals(normals);
                mesh.subMeshCount=sub.Count;int j=0;foreach(var t in sub.Values) mesh.SetTriangles(t,j++,false);
                mesh.RecalculateBounds();
                var meshPath=KitFolder+"Meshes/"+shape.Name+".asset";
                var existing=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if(existing) { EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);mesh=existing;EditorUtility.SetDirty(mesh); }
                else AssetDatabase.CreateAsset(mesh,meshPath);
                var go=new GameObject(shape.Name);
                try
                {
                    go.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterials=sub.Keys.Select(k=>palette[k]).ToArray();
                    renderer.receiveShadows=true;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
                    var prefab=PrefabUtility.SaveAsPrefabAsset(go,KitFolder+"Prefabs/"+shape.Name+".prefab");
                    if(!prefab) throw new IOException("Could not save "+shape.Name);
                    prefabs.Add(prefab);
                }
                finally { Object.DestroyImmediate(go); }
            }
            AssetDatabase.SaveAssets();
            if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(KitReview) && !AssetDatabase.CopyAsset(ScenePath,KitReview))
                throw new IOException("Cannot copy restored F to review.");
            var scene=EditorSceneManager.OpenScene(KitReview,OpenSceneMode.Single);
            var roots=scene.GetRootGameObjects();
            var land=roots.Single(r=>r.name==GeographyAuthoring.LandRoot).transform.Find("SW");
            var nature=roots.Single(r=>r.name==GeographyAuthoring.AnchorRoot).transform.Find("SW/"+RootName);
            if(!land || !nature) throw new InvalidOperationException("Bake restored SW and nature first.");
            var surface=new Surface(land);var guard=new Protection(roots);
            if(surface.faces.Any(f=>f.id==28 || f.id==100)) throw new InvalidOperationException("Restore meadow before building the review.");
            // Spatial occupancy of the existing woodland, excluding its flat Forest Bed.
            var occupied=new HashSet<Vector2Int>();
            foreach(var f in nature.GetComponentsInChildren<MeshFilter>())
                if(!f.name.StartsWith("Bed ",StringComparison.Ordinal))
                    foreach(var vertex in f.sharedMesh.vertices)
                    {
                        var p=f.transform.TransformPoint(vertex);occupied.Add(StoneCell(new Vector2(p.x,p.z)));
                    }
            var desired=new[]{new Vector2(-790,-850),new Vector2(-805,-900),new Vector2(-750,-850),new Vector2(-750,-900)};
            var placements=new List<Vector3>();
            for(int i=0;i<shapes.Length;i++)
            {
                Vector3? best=null;float bestDistance=float.PositiveInfinity;
                // Editor-only bounded search. Prefer the authored review meadow; require actual flat ground.
                for(float z=Area.yMin+24;z<Area.yMax-24;z+=5)
                    for(float x=Area.xMin+24;x<Area.xMax-24;x+=5)
                    {
                        var p=new Vector2(x,z);float d=(p-desired[i]).sqrMagnitude;
                        if(d>=bestDistance || guard.Excluded(p) || placements.Any(q=>(new Vector2(q.x,q.z)-p).sqrMagnitude<25*25)) continue;
                        if(!surface.Sample(p,out float y,out var normal) || normal.y<.98f) continue;
                        var cell=StoneCell(p);bool blocked=false;
                        for(int dz=-4;dz<=4 && !blocked;dz++) for(int dx=-4;dx<=4;dx++)
                            if(occupied.Contains(cell+new Vector2Int(dx,dz))) { blocked=true;break; }
                        if(blocked) continue;
                        // Every rock vertex projection must lie close to the same grass plane.
                        foreach(var v in shapes[i].Vertices)
                        {
                            var q=p+new Vector2(v.x,v.z);
                            if(guard.Excluded(q) || !surface.Sample(q,out float h,out var n) || n.y<.975f || Mathf.Abs(h-y)>.45f)
                            {blocked=true;break;}
                        }
                        if(blocked) continue;
                        best=new Vector3(x,y,z);bestDistance=d;
                    }
                if(!best.HasValue) throw new InvalidOperationException("No safe flat site for "+shapes[i].Name+"; prefabs are saved, F unchanged.");
                placements.Add(best.Value);
            }
            var old=roots.SingleOrDefault(r=>r.name==KitRoot);if(old) Object.DestroyImmediate(old);
            var root=new GameObject(KitRoot);SceneManager.MoveGameObjectToScene(root,scene);
            for(int i=0;i<prefabs.Count;i++)
            {
                var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[i],scene);
                obj.transform.SetParent(root.transform,false);obj.transform.position=placements[i];
                Debug.Log($"StoneKit {shapes[i].Name}: {shapes[i].Faces.Length/4} triangles at {placements[i]:F2}");
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save review scene.");
            Selection.activeGameObject=root;
            if(SceneView.lastActiveSceneView!=null) SceneView.lastActiveSceneView.LookAt(placements[0],Quaternion.Euler(50,0,0),100f);
            Debug.Log("Stone kit review saved. Working F untouched by the kit.");
        }
        private static Vector2Int StoneCell(Vector2 p)=>new Vector2Int(Mathf.FloorToInt(p.x/2),Mathf.FloorToInt(p.y/2));
        private static Material KitMaterial(Material source,string name,Color color)
        {
            var path=KitFolder+"Materials/"+name+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!material){material=new Material(source){name=name};AssetDatabase.CreateAsset(material,path);}
            material.SetColor("_BaseColor",color);if(material.HasProperty("_Color"))material.SetColor("_Color",color);
            EditorUtility.SetDirty(material);return material;
        }
    }
}
