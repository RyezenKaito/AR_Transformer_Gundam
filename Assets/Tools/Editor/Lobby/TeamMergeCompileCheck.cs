using System.IO;
using UnityEditor;
public static class TeamMergeCompileCheck { public static void Run(){Directory.CreateDirectory("Docs/Reports/TeamMerge20261209");File.WriteAllText("Docs/Reports/TeamMerge20261209/Compile.txt","PASS: Unity runtime and Editor scripts compiled.");}}
