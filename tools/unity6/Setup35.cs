using System;
using UnityEditor;
using UnityEngine;

// Blueprinter's Project Setup window, step by step from the command line (-executeMethod). Local to this project, not part of a mod.
public static class Setup35
{
    static string Env(string n) => Environment.GetEnvironmentVariable(n) ?? throw new Exception(n + " is not set");

    static void Run(Action a)
    {
        try { a(); EditorApplication.Exit(0); }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    public static void Assemblies() => Run(() => Blueprinter.GameAssemblies.Import(Env("NO_MANAGED"), Env("NO_VERSION")));
    public static void Assets() => Run(() => Blueprinter.AssetRipperImporter.Import(Env("NO_EXPORT")));
    public static void OpIndex() => Run(() => Blueprinter.OpReferenceIndex.Refresh());
}
