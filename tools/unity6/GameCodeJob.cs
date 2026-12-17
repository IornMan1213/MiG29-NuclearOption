using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Unity 6 clears foreign DLLs out of Library/ScriptAssemblies on every start, and without the game's Assembly-CSharp there it finds no
// class for any of the game's components. So: start, put the DLLs back, reload the scripts, then run the job (NO_JOB=Type.Method).
[InitializeOnLoad]
public static class GameCodeJob
{
    const string Key = "GameCodeJob";

    static GameCodeJob()
    {
        if (SessionState.GetString(Key, "") != "reloading") return;
        SessionState.SetString(Key, "run");
        EditorApplication.update += RunOnce;
    }

    public static void Start()
    {
        Blueprinter.GameAssemblySync.Synchronize();
        SessionState.SetString(Key, "reloading");
        EditorUtility.RequestScriptReload();
    }

    static void RunOnce()
    {
        EditorApplication.update -= RunOnce;
        var job = Environment.GetEnvironmentVariable("NO_JOB");
        try
        {
            Debug.Log($"[Job] {job}; game code in place: {File.Exists("Library/ScriptAssemblies/Assembly-CSharp.dll")}");
            int dot = job.LastIndexOf('.');
            Type type = null;
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies()) type = type ?? a.GetType(job.Substring(0, dot), false);
            type.GetMethod(job.Substring(dot + 1), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public).Invoke(null, null);
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }
}
