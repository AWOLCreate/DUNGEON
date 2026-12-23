using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;
using Debug=UnityEngine.Debug;

// RR-003: the release build carries the chosen names (DUNGEON by Xero Studios), and Unity keeps a game's save folder
// and settings under those names. Builds made before were "Dungeon" by "DefaultCompany". On the first launch under the new
// names, before anything reads a save or a setting, this copies the old save folder and the old settings over:
//   %USERPROFILE%\AppData\LocalLow\DefaultCompany\Dungeon\Saves   ->  ...\LocalLow\Xero Studios\DUNGEON\Saves
//   HKCU\Software\DefaultCompany\Dungeon                          ->  HKCU\Software\Xero Studios\DUNGEON
// It copies, never moves: the old copies stay as they were, as a backup. Each copied file is checked byte for byte
// (SHA-256) and every old setting must be present afterwards; anything short of that removes what was copied and
// tries again next launch. A note in the new folder records what happened, and its presence means "done".
public static class SaveMigration
{
    public const string OldCompany="DefaultCompany",OldProduct="Dungeon";
    public const string Note="migrated-from-DefaultCompany.txt";
    public static string LastResult {get;private set;}="";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void OnLaunch()
    {
        if(Application.isEditor || Application.platform!=RuntimePlatform.WindowsPlayer)return;
        if(Cheats.On)return;   // the test build starts with nothing of the person's
        if(Application.companyName==OldCompany && Application.productName==OldProduct)return;
        try{Run(Application.persistentDataPath,Path.Combine(Directory.GetParent(Application.persistentDataPath).Parent.FullName,OldCompany,OldProduct),
            $@"HKCU\Software\{OldCompany}\{OldProduct}",$@"HKCU\Software\{Application.companyName}\{Application.productName}");}
        catch(Exception e){LastResult="Migration failed: "+e.Message;Debug.LogWarning("SaveMigration: "+e);}
    }

    // Also the entry for tests, which pass scratch folders and scratch registry keys.
    public static bool Run(string newData,string oldData,string oldKey,string newKey)
    {
        Directory.CreateDirectory(newData);
        string note=Path.Combine(newData,Note);
        if(File.Exists(note)){LastResult="Already migrated.";return true;}
        var lines=new List<string>{$"Migration on {DateTime.Now:yyyy-MM-dd HH:mm:ss} from {oldData} and {oldKey}"};
        bool ok=true,inUse=false;

        // The save folder.
        string from=Path.Combine(oldData,"Saves"),to=Path.Combine(newData,"Saves");
        if(!Directory.Exists(from))lines.Add("No old save folder: nothing to copy.");
        else if(Directory.Exists(to) && Directory.EnumerateFiles(to).Any()){inUse=true;lines.Add("The new save folder already holds files: the game has been played under the new names, so neither the saves nor the settings are copied over it.");}
        else
        {
            Directory.CreateDirectory(to);
            var copied=new List<string>();
            foreach(var file in Directory.GetFiles(from))
            {
                string target=Path.Combine(to,Path.GetFileName(file));
                File.Copy(file,target,false);copied.Add(target);
                if(Hash(file)!=Hash(target)){ok=false;lines.Add("Copy of "+Path.GetFileName(file)+" does not match: undone.");break;}
                lines.Add($"Copied {Path.GetFileName(file)} ({new FileInfo(file).Length} bytes), SHA-256 matches.");
            }
            if(!ok)foreach(var c in copied)File.Delete(c);
        }

        // The settings and progression stores (PlayerPrefs, in the registry).
        if(ok && !inUse)
        {
            var oldNames=Values(oldKey);
            if(oldNames==null)lines.Add("No old settings key: nothing to copy.");
            else
            {
                int code=Reg($"copy \"{oldKey}\" \"{newKey}\" /s /f",out _);
                var newNames=Values(newKey)??new HashSet<string>();
                var missing=oldNames.Where(n=>!newNames.Contains(n)).ToList();
                if(code!=0 || missing.Count>0){ok=false;lines.Add($"Settings copy incomplete (reg exit {code}, {missing.Count} of {oldNames.Count} missing).");}
                else lines.Add($"Copied {oldNames.Count} settings values; all present under {newKey}.");
            }
        }

        LastResult=string.Join(" ",lines.Skip(1));
        if(ok)File.WriteAllLines(note,lines);
        Debug.Log("SaveMigration: "+(ok?"done. ":"not finished, will retry. ")+LastResult);
        return ok;
    }

    static string Hash(string path){using var sha=SHA256.Create();using var s=File.OpenRead(path);return Convert.ToBase64String(sha.ComputeHash(s));}

    // The value names under a key (not its subkeys), or null when the key does not exist.
    static HashSet<string> Values(string key)
    {
        if(Reg($"query \"{key}\"",out var output)!=0)return null;
        var names=new HashSet<string>();
        foreach(var raw in output.Split('\n'))
        {
            var line=raw.TrimEnd('\r');
            if(!line.StartsWith("    "))continue;
            var parts=line.Trim().Split(new[]{"    "},StringSplitOptions.None);
            if(parts.Length>=2)names.Add(parts[0]);
        }
        return names;
    }
    static int Reg(string arguments,out string output)
    {
        var info=new ProcessStartInfo("reg.exe",arguments){UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true};
        using var p=Process.Start(info);
        output=p.StandardOutput.ReadToEnd();p.StandardError.ReadToEnd();
        p.WaitForExit(15000);
        return p.HasExited?p.ExitCode:-1;
    }
}
