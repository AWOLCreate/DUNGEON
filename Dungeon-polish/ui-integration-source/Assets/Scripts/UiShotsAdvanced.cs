using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;

public sealed partial class UiShots
{
    IEnumerator AdvancedStates()
    {
        yield return Load("CampScene");
        string oldSkills=CharacterSkills.StorageKey,oldCamp=CampWorks.StorageKey,oldGuild=GuildStanding.StorageKey;
        bool oldArmory=StartingArmory.Enabled;
        string key="Dungeon.UIAdvanced."+System.Diagnostics.Process.GetCurrentProcess().Id;
        const BindingFlags instance=BindingFlags.Instance|BindingFlags.NonPublic;
        var skills=Me.GetComponent<SkillsPanel>();
        if(skills && skills.IsOpen)skills.Close();
        CharacterSkills.UseStore(key+".Skills");
        CampWorks.StorageKey=key+".Camp";CampWorks.Reload();
        GuildStanding.StorageKey=key+".Guild";
        StartingArmory.Enabled=false;
        MadeKeyboard();
        try
        {
            CharacterSkills.ResetCharacter();ThiefLedger.Reset();CampWorks.ResetCamp();GuildStanding.ResetStanding();
            var bag=Me.GetComponent<Inventory>();
            bag.ClearItems();bag.capacity=200;bag.baseMaxWeight=100000;
            if(!CharacterSkills.ChoosePreset(StartingPreset.Knight,bag,out var why))Debug.LogError(why);
            var combat=Me.GetComponent<CombatController>();
            float readyBy=Time.realtimeSinceStartup+5;
            while(!combat.CanInteract && Time.realtimeSinceStartup<readyBy)yield return null;
            if(!combat.CanInteract)Debug.LogError("Starting kit did not finish equipping");
            var journal=(ExpeditionJournal)typeof(ExpeditionJournal).GetField("live",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            var campPage=typeof(ExpeditionJournal).GetField("campPage",instance);
            void CloseJournal(){if(ExpeditionJournal.Open)typeof(ExpeditionJournal).GetMethod("Close",instance).Invoke(journal,null);}
            for(int i=0;i<5;i++)
            {
                ExpeditionJournal.Show(5);campPage.SetValue(journal,i);
                if(!ExpeditionJournal.Open)Debug.LogError("Locked Camp page did not open: "+i);
                yield return null;
                yield return Shot("camp_locked_"+i);
            }
            CloseJournal();
            GuildStanding.Award("ui-fixture",GuildStanding.Ranks.Last().needs,"UI verification fixture");
            GuildStanding.Award("campaign:ui-fixture",1,"UI verification campaign banner");
            bag.gold=100000;
            foreach(var f in CampWorks.Facilities)
            {
                foreach(var material in f.materials[0])
                {
                    var def=CampWorks.Mineral(material.mineral);
                    if(!def || !bag.AddItem(def.Create(material.count)))Debug.LogError("Cannot supply "+material.mineral);
                }
                if(!CampWorks.Build(f.id,bag,out why))Debug.LogError("Cannot build "+f.id+": "+why);
            }
            var copper=CampWorks.Mineral("copper");
            if(copper)
            {
                bag.AddItem(copper.Create(2));
                int at=bag.items.FindLastIndex(item=>item.definition==copper && !item.equipped);
                if(!CampWorks.Deposit(bag,at,out why))Debug.LogError("Cannot populate warehouse: "+why);
            }
            for(int i=0;i<5;i++)
            {
                ExpeditionJournal.Show(5);campPage.SetValue(journal,i);
                if(!ExpeditionJournal.Open)Debug.LogError("Built Camp page did not open: "+i);
                yield return null;
                yield return Shot("camp_built_"+i);
            }
            CloseJournal();
            foreach(var t in ThiefLedger.Talents)ThiefLedger.Discover(t.id,"UI verification fixture",out _);
            var panel=ThiefPanel.Live;
            var tab=typeof(ThiefPanel).GetField("tab",instance);
            var scroll=typeof(ThiefPanel).GetField("talentScroll",instance);
            var branches=ThiefLedger.Talents.Select(t=>t.branch).Distinct().ToArray();
            panel.Toggle();
            if(!panel.Open){Debug.LogError("Talents did not open");yield break;}
            for(int i=0;i<branches.Length;i++)
            {
                tab.SetValue(panel,i);scroll.SetValue(panel,Vector2.zero);
                yield return null;
                yield return Shot("talents_"+branches[i].ToLowerInvariant());
                Line($"talent branch {branches[i]}, discovered {ThiefLedger.Talents.Count(t=>t.branch==branches[i] && ThiefLedger.Discovered(t.id))}");
            }
            int lore=Array.IndexOf(branches,"Lore");
            tab.SetValue(panel,lore);scroll.SetValue(panel,new Vector2(0,10000));
            yield return null;yield return null;
            yield return Shot("talents_lore_bottom_locked");
            if(((Vector2)scroll.GetValue(panel)).y<=0)Debug.LogError("Lore did not scroll to its later cards");
            panel.Close();
            if(!CharacterSkills.AwardCampaign("ui-advanced-attributes",CharacterStats.Count*6,out why))Debug.LogError(why);
            if(!CharacterSkills.Allocate(Enumerable.Repeat(6,CharacterStats.Count).ToArray(),out why))Debug.LogError(why);
            ThiefLedger.Grant(ThiefLedger.Per*20);
            if(!ThiefLedger.Spend("identify",out why))Debug.LogError("Identify fixture failed: "+why);
            if(ThiefLedger.StateOf("identify")!=ThiefLedger.State.Learned)Debug.LogError("Identify did not reach Learned state");
            panel.Toggle();tab.SetValue(panel,lore);scroll.SetValue(panel,Vector2.zero);
            if(!panel.Open)Debug.LogError("Learned talents page did not open");
            yield return null;
            yield return Shot("talents_lore_learned_eligible");
            scroll.SetValue(panel,new Vector2(0,10000));yield return null;yield return null;
            yield return Shot("talents_lore_bottom_eligible");
            Line($"advanced coverage {branches.Length} talent branches, 10 camp states, learned/eligible/locked cards and Lore scroll");
            panel.Close();
            if(((Vector2)scroll.GetValue(panel)).y<=0)Debug.LogError("Eligible Lore cards did not scroll");
        }
        finally
        {
            if(ThiefPanel.Live)ThiefPanel.Live.Close();
            if(skills && skills.IsOpen)skills.Close();
            CharacterSkills.ResetCharacter();ThiefLedger.Reset();CampWorks.ResetCamp();GuildStanding.ResetStanding();
            CharacterSkills.UseStore(oldSkills);CampWorks.StorageKey=oldCamp;CampWorks.Reload();GuildStanding.StorageKey=oldGuild;
            StartingArmory.Enabled=oldArmory;
            if(keys!=null){UnityEngine.InputSystem.InputSystem.RemoveDevice(keys);keys=null;}
        }
    }
}

