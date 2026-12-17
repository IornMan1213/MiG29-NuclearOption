# Building in Unity 6 (game 0.35 and newer)

The game runs on Unity 6000.3.28f1 since 0.35. A Blueprinter project in that version builds jets with 0.35's own components. The old
2022.3 project still builds too: the plugin then fills the gaps at load (`unity/MiG29Instruments/ColdFront.cs`).

NOBlueprinter-Editor is made for 2022.3 (as of e441cd7, December 2026). It compiles in Unity 6 unchanged; these are the differences.

1. **Project.** A new folder with the old project's `ProjectSettings` and `Assets/Settings`, NOBlueprinter-Editor as
   `Packages/com.nikkorap.blueprinter`, and a manifest with the editor's own versions: URP 17.3.0, Addressables 2.10.3, uGUI 2.0.0
   (TextMesh Pro is part of it), Test Framework 1.6.0, the `com.unity.modules.*`. Install Windows Build Support (Mono).
2. **Sound field.** Unity 6 saves an AudioSource's clip as `m_Resource`. Add `{ "m_Resource", "clip" },` beside `m_audioClip` in
   `RuntimeMemberPathRemap` (`Editor/Build/ModBuilder.cs`), or every stock sound on the jet stays silent.
3. **Export.** AssetRipper 2.0.0 (the free one), Script Content Level 1, Script Export Format Decompilation. Then
   `python3 tools/unity6/fix_export.py <ExportedProject/Assets>`.
4. **Game code.** Unity 6 clears foreign DLLs out of `Library/ScriptAssemblies` on every start, and without the game's
   Assembly-CSharp there no game component has a class. `GameCodeJob.Start` puts it back from inside the editor, reloads the scripts
   and then runs the method named in `NO_JOB`. Copy `GameCodeJob.cs` and `Setup35.cs` to `Assets/Editor/Setup35/`.
5. **Setup steps**, each a run of `Unity -batchmode -nographics -projectPath <project>`:
   - `-executeMethod Setup35.Assemblies` with `NO_MANAGED=<game>/NuclearOption_Data/Managed` and `NO_VERSION=0.35.0`, then one run with `-quit`
   - `-executeMethod GameCodeJob.Start` with `NO_JOB=Setup35.Assets` and `NO_EXPORT=<ExportedProject/Assets>`
   - `-executeMethod GameCodeJob.Start` with `NO_JOB=Setup35.OpIndex`
6. **Build.** `tools/build_mig29.ps1 -Project <project> -Unity <6000.3.28f1 editor>` sees the project's version and takes this route.
   The first build also packs all of the game's assets for reference (about 40 minutes, mostly shaders); later ones reuse that.

Other things 0.35 changed for a jet's builder: the LODGroup sits on the cockpit part, not the root; a joint with 20 or more solver
iterations is a spring hinge; loadouts are `DefaultPlayerLoadout` and `_mounts[].WeaponMount`.
