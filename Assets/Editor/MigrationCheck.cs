using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;
using Debug=UnityEngine.Debug;

// RR-003: SaveMigration copies the save folder and settings key of the old names to the new ones, checks them, and
// keeps the old ones. Exercised on scratch folders and a scratch registry key, never the person's.
//   Unity -batchmode -executeMethod MigrationCheck.Run     prints "MIGRATE results N checks, M failures"
public static class MigrationCheck
{
    static int count,errors;
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("MIGRATE FAIL "+what);}else Debug.Log("MIGRATE ok "+what);}
    static int Reg(string args){var p=Process.Start(new ProcessStartInfo("reg.exe",args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true});p.StandardOutput.ReadToEnd();p.StandardError.ReadToEnd();p.WaitForExit(15000);return p.ExitCode;}
    public static void Run()
    {
        string root=Path.Combine(Path.GetTempPath(),"DungeonMigrationCheck");
        string oldKey=@"HKCU\Software\DungeonMigrationCheck\Old",newKey=@"HKCU\Software\DungeonMigrationCheck\New";
        try
        {
            if(Directory.Exists(root))Directory.Delete(root,true);
            string oldData=Path.Combine(root,"DefaultCompany","Dungeon"),newData=Path.Combine(root,"Xero Studios","DUNGEON");
            Directory.CreateDirectory(Path.Combine(oldData,"Saves"));
            File.WriteAllText(Path.Combine(oldData,"Saves","dungeon.save"),"{\"campaign\":\"the person's\"}");
            File.WriteAllBytes(Path.Combine(oldData,"Saves","dungeon.save.bak"),new byte[]{1,2,3,4,5});
            Reg($"delete \"HKCU\\Software\\DungeonMigrationCheck\" /f");
            Reg($"add \"{oldKey}\" /v Dungeon.Settings.Volume_h1 /t REG_DWORD /d 7 /f");
            Reg($"add \"{oldKey}\" /v Dungeon.Character.Skills_h2 /t REG_BINARY /d 41424300 /f");
            // The new key already holds what Unity writes at start (window size): the copy must merge, not need an empty key.
            Reg($"add \"{newKey}\" /v Screenmanager_h3 /t REG_DWORD /d 1 /f");

            bool done=SaveMigration.Run(newData,oldData,oldKey,newKey);
            string saved=Path.Combine(newData,"Saves","dungeon.save");
            Ok(done && File.Exists(saved) && File.ReadAllText(saved).Contains("the person's") && File.Exists(Path.Combine(newData,"Saves","dungeon.save.bak")),
                "the save folder is copied to the new names: "+SaveMigration.LastResult);
            Ok(File.Exists(Path.Combine(oldData,"Saves","dungeon.save")),"the old save stays where it was, as a backup");
            Ok(Reg($"query \"{newKey}\" /v Dungeon.Settings.Volume_h1")==0 && Reg($"query \"{newKey}\" /v Dungeon.Character.Skills_h2")==0 && Reg($"query \"{newKey}\" /v Screenmanager_h3")==0,
                "every old setting is under the new key, beside what was there");
            Ok(Reg($"query \"{oldKey}\" /v Dungeon.Settings.Volume_h1")==0,"the old settings stay too");
            Ok(File.Exists(Path.Combine(newData,SaveMigration.Note)),"a note records the migration");

            // Played under the new names, then launched again: nothing is copied over the newer save.
            File.WriteAllText(saved,"{\"campaign\":\"played since\"}");
            Ok(SaveMigration.Run(newData,oldData,oldKey,newKey) && File.ReadAllText(saved).Contains("played since"),"a second launch copies nothing over newer play");

            // A new folder that already holds a save (and no note) is never overwritten.
            File.Delete(Path.Combine(newData,SaveMigration.Note));
            Reg($"add \"{newKey}\" /v Dungeon.Settings.Volume_h1 /t REG_DWORD /d 9 /f");
            SaveMigration.Run(newData,oldData,oldKey,newKey);
            Ok(File.ReadAllText(saved).Contains("played since") && SaveMigration.LastResult.Contains("neither") && Reg($"query \"{newKey}\" /v Dungeon.Settings.Volume_h1")==0,"a save already under the new names is left alone, settings too: "+SaveMigration.LastResult);

            // Nothing old at all: a clean start, marked done.
            string fresh=Path.Combine(root,"Fresh","DUNGEON");
            Ok(SaveMigration.Run(fresh,Path.Combine(root,"Nobody"),@"HKCU\Software\DungeonMigrationCheck\Missing",@"HKCU\Software\DungeonMigrationCheck\Fresh") && File.Exists(Path.Combine(fresh,SaveMigration.Note)),
                "a first-time player has nothing to copy: "+SaveMigration.LastResult);
        }
        catch(System.Exception e){Ok(false,"exception "+e);}
        finally
        {
            Reg("delete \"HKCU\\Software\\DungeonMigrationCheck\" /f");
            if(Directory.Exists(root))Directory.Delete(root,true);
        }
        Debug.Log($"MIGRATE results {count} checks, {errors} failures");
        if(Application.isBatchMode)EditorApplication.Exit(errors==0?0:1);
    }
}
