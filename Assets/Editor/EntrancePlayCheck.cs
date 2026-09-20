using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Records opening-state evidence in Temp while testing in the editor.</summary>
[InitializeOnLoad]
public static class EntrancePlayCheck
{
    static double started, next;
    static EntrancePlayCheck()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if(state == PlayModeStateChange.EnteredPlayMode)
            {
                started=EditorApplication.timeSinceStartup; next=0;
                Directory.CreateDirectory("Temp"); File.WriteAllText("Temp/EntrancePlayCheck.txt", "Opening runtime check\n");
                EditorApplication.update -= Sample;
                EditorApplication.update += Sample;
            }
            else if(state == PlayModeStateChange.ExitingPlayMode) EditorApplication.update -= Sample;
        };
    }
    static void Sample()
    {
        double elapsed=EditorApplication.timeSinceStartup-started;
        if(elapsed<next) return;
        var sequence=Object.FindAnyObjectByType<BridgeEntranceSequence>();
        if(sequence)
        {
            var desktop=sequence.player.GetComponent<NatureDesktopPreview>();
            File.AppendAllText("Temp/EntrancePlayCheck.txt",$"t={elapsed:F1} movementAllowed={desktop.MovementAllowed} fade={sequence.fade.color.a:F2} sun={(sequence.sunriseLight ? sequence.sunriseLight.intensity : -1):F3} status={sequence.status.text}\n");
        }
        next=elapsed+2;
        if(elapsed>15) EditorApplication.update -= Sample;
    }
}
