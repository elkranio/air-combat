using System;
using System.Threading.Tasks;
using AirCombat;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Invoke with Pipeline script run in Play Mode. This file is outside Unity's
// import set. The production flight motor and follow rig drive the review.
public static class FlightReview
{
    static FlightController Player()
    {
        string path=SceneManager.GetActiveScene().path;
        if(!EditorApplication.isPlaying || (path!=M01BedrockStudy.BedrockBake.Working &&
            !path.StartsWith(M01BedrockStudy.BedrockBake.Root,StringComparison.Ordinal)))
            throw new InvalidOperationException("Run the review in the working or study scene in Play Mode.");
        var launch=UnityEngine.Object.FindAnyObjectByType<Mission01LaunchSequence>();
        if(!launch || launch.State!=Mission01LaunchSequence.Phase.Flight)
            throw new InvalidOperationException("Wait for M01 flight handover before framing the ridge.");
        return UnityEngine.Object.FindAnyObjectByType<FlightController>();
    }

    public static string Pose()
    {
        var player=Player();
        player.transform.SetPositionAndRotation(new Vector3(-936,78,-716),Quaternion.identity);
        UnityEngine.Object.FindAnyObjectByType<ArcadeCameraFollow>().SnapToAircraft();
        EditorApplication.isPaused=true;
        return Camera.main.name+" "+Camera.main.transform.position.ToString("F4")+" "+Camera.main.transform.eulerAngles;
    }

    public static async Task<string> Fly(int direction)
    {
        if(Math.Abs(direction)!=1) throw new ArgumentOutOfRangeException(nameof(direction));
        var player=Player();
        player.transform.SetPositionAndRotation(new Vector3(-936,78,-625-direction*98),
            Quaternion.Euler(0,direction>0?0:180,0));
        player.PrepareCruiseHandover();
        UnityEngine.Object.FindAnyObjectByType<ArcadeCameraFollow>().SnapToAircraft();
        EditorApplication.isPaused=false;
        var start=DateTime.UtcNow;
        try
        {
            while((player.transform.position.z+625)*direction<98 && player.enabled)
            {
                if((DateTime.UtcNow-start).TotalSeconds>30) throw new TimeoutException("Pass did not reach the endpoint.");
                await Task.Delay(25);
            }
            Player();
            return player.transform.position.ToString("F2");
        }
        finally { EditorApplication.isPaused=true; }
    }
}
