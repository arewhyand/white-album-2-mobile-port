// SPDX-License-Identifier: Apache-2.0
using Godot;
using System;
using System.Linq;
using GDict=Godot.Collections.Dictionary;
using GArray=Godot.Collections.Array;

public partial class Wa2PhoneUi
{
    public Wa2MobileExtrasMenu SharedExtras {get;private set;}
    private PackedScene _phoneExtrasScene;
    private ulong _phoneExtrasGameId;
    private GDict _phonePreferences=new();
    private bool _voiceOver;
    private bool _systemLowPower, _refreshPowerSettings;
    private string _extrasCategory="";
    private static readonly (string action,string title,string[] labels)[] PhoneChoices={
        ("native_orientation","Orientation",new[]{"Automatic","Portrait","Landscape"}),
        ("native_text_size","Text size",new[]{"Small","Default","Large"}),
        ("native_text_layout","Text layout",new[]{"Dialogue panel","Full-screen reading"}),
        ("native_scene_layout","Scene layout",new[]{"Original framing","Portrait composition"}),
        ("native_low_power","Low Power Mode",new[]{"Follow System","On","Off"}),
        ("native_mix_audio","Allow other audio",new[]{"Off","On"}),
        ("native_animations","Menu animations",new[]{"Off","Subtle","Standard"}),
        ("native_tap_feedback","Touch feedback",new[]{"Off","Subtle snowflake","Larger snowflake"}),
        ("native_backdrop","Backdrop",new[]{"Plain","Soft scene colors","Winter ornaments"})
    };
    private int PhonePreference(string action)=>_phonePreferences.TryGetValue(action,out var value)?value.AsInt32():action switch {
        "native_text_size" or "native_tap_feedback"=>1,"native_animations"=>2,_=>0};
    private bool LowPowerActive=>PhonePreference("native_low_power") switch {1=>true,2=>false,_=>_systemLowPower};
    private bool IsPowerLocked(string action)=>LowPowerActive && action is ("native_animations" or "native_tap_feedback");
    private void PlatformRequest(GDict request)
    {
        if(OS.GetName()=="iOS")wa2_phone_present(Json.Stringify(request));
        else if(OS.GetName()=="Android") AndroidPlatformRequest(request);
        else if(!Wa2UiInspection.Enabled)throw new PlatformNotSupportedException("This action requires a mobile build.");
    }
    private bool PresentSharedExtras(GDict model)
    {
        var game=Wa2EngineMain.Engine;
        if(game==null || _screen.X<=0 || _voiceOver)return false;
        if(SharedExtras==null)
        {
            Resume();Dismiss();game.StopAutoMode();game.StopSkip();
            // Keep the managed scene alive across close/reopen. Reload its
            // localized resources when another game or translation mounts.
            if(_phoneExtrasScene==null || _phoneExtrasGameId!=game.GetInstanceId())
            {
                _phoneExtrasScene=ResourceLoader.Load<PackedScene>("res://scene/MobileExtras.tscn",
                    cacheMode:ResourceLoader.CacheMode.IgnoreDeep);
                _phoneExtrasGameId=game.GetInstanceId();
            }
            SharedExtras=_phoneExtrasScene.Instantiate<Wa2MobileExtrasMenu>();
            SharedExtras.OpenedFromOptions=game.UiMgr.UiQueue.Count>0 && game.UiMgr.UiQueue.Peek()==game.UiMgr.OptionsMenu;
            SharedExtras.ZIndex=10;game.UiMgr.AddChild(SharedExtras);_modal=SharedExtras;game.UiMgr.UiQueue.Push(SharedExtras);
            SharedExtras.Bind(ActivateExtra,()=>{Resume();RestoreSharedMenu();});
            SharedExtras.ConfigureMobileViewport(_screen,_safeArea);SharedExtras.ShowModel(model,true);
            if(SharedExtras.OpenedFromOptions)game.UiMgr.OptionsMenu.Hide();
            SharedExtras.Show();SharedExtras.Open();
        }
        else SharedExtras.ShowModel(model);
        _legacyUi=true;return true;
    }
    public void OpenSharedPhoneSettings(string category="")
    {
        _extrasCategory=category;ShowSettings();
    }
    private void PresentPhoneSettings(GArray all)
    {
        if(!new[]{"Display","Reading","Touch","System"}.Contains(_extrasCategory))_extrasCategory="Display";
        string[] actions=_extrasCategory switch {
            "Display"=>new[]{"native_low_power","native_orientation","native_scene_layout","native_backdrop",
                "setting:hide_character_portraits","setting:background_dim"},
            "Reading"=>new[]{"native_text_size","setting:reader_spacing","native_text_layout","setting:reader_page_tint","setting:read_per_translation","setting:"+Wa2ChapterProgress.Preference},
            "Touch"=>new[]{"setting:dock_style","setting:dock_left_handed","setting:dock_quick_shortcuts","setting:reader_tap_anywhere","setting:reader_next_swipe","setting:reader_backlog_swipe","setting:checkskip","setting:"+Wa2StoryHaptics.Preference,"native_animations","native_tap_feedback"},
            _=>new[]{"languages","native_mix_audio","setting:auto_resume","setting:yes_no","setting:hide_save_previews","save_transfers","setting:translation_notices","restore_notices","confirm_title","game_setup","resource_diagnostics","licenses"}};
        var rows=new GArray();
        if(_extrasCategory=="Display") {
            var game=Wa2EngineMain.Engine;
            bool active=game.State==Wa2EngineMain.GameState.TITLE || game.State==Wa2EngineMain.GameState.GAME && game.UiMgr.UiQueue.Contains(game.AdvMain) && !game.IsMovieActive;
            rows.Add(new GDict {["title"]="Customize layout",["action"]="edit_hud_layout",["group"]="LAYOUT",["enabled"]=active,
                ["detail"]=active?"Pinch to resize. Raise or lower the tools to reach covered areas.":"Open during a story to arrange the reading screen."});
        }
        if(_extrasCategory=="System"){
            var translations=BuildTranslationRows(out string explanation).Select(v=>v.AsGodotDictionary()).ToArray();
            foreach(var row in translations.OrderBy(r=>r["action"].AsString().StartsWith("translation:")?0:r["action"].AsString()=="apply_translation"?1:2)){
                string action=row["action"].AsString();row["presentation"]=action.StartsWith("translation:")?"translation":"management";
                row["group"]=action.StartsWith("translation:")?"TRANSLATION SETTING":action=="apply_translation"?"APPLY SELECTION":"PATCH MANAGEMENT";
                if(action=="native_import_translation")row["title"]="Import translation";
                if(action=="native_mao_release")row["title"]="MAO TL source";
                rows.Add(row);
            }
        }
        foreach(string action in actions)
        {
            var row=all.Select(v=>v.AsGodotDictionary()).FirstOrDefault(r=>r["action"].AsString()==action);
            if(row==null)continue;
            var choice=PhoneChoices.FirstOrDefault(c=>c.action==action);
            if(choice.labels!=null){
                row["kind"]="option";row["choices"]=new GArray(choice.labels.Select(x=>Variant.From(x)));
                row["values"]=new GArray(Enumerable.Range(0,choice.labels.Length).Select(x=>Variant.From(x)));
                row["selected"]=IsPowerLocked(action)?0:PhonePreference(action);row["choicePrefix"]="phone_choice:"+action;
            } else if(action.StartsWith("setting:"))row["selected"]=Wa2EngineMain.Engine.Prefs.GetConfig(action[8..]);
            string[] shortChoices=action switch {
                "native_orientation"=>new[]{"Auto","Portrait","Landscape"},
                "native_scene_layout"=>new[]{"Original","Portrait"},
                "native_text_layout"=>new[]{"Dialogue","Full page"},
                "native_tap_feedback"=>new[]{"Off","Subtle","Larger"},
                "native_backdrop"=>new[]{"Plain","Soft colors","Winter"},
                "setting:read_per_translation"=>new[]{"Shared","Per translation"},
                "setting:checkskip"=>new[]{"Off","On"},
                "setting:auto_resume"=>new[]{"Title","Resume"},_=>null};
            if(shortChoices!=null)row["choices"]=new GArray(shortChoices.Select(x=>Variant.From(x)));
            if(action=="native_low_power")
                row["status"]=LowPowerActive?"Active":"Inactive";
            else if(IsPowerLocked(action))
                row["status"]="Off while Low Power Mode is active";
            if(action=="setting:dock_style")row["detail"]=Wa2EngineMain.Engine.Prefs.GetConfig("dock_style") switch {
                1=>"Tap the double arrow to show the save and load controls.",
                2=>"Tap the double arrow to show the reading dock.",
                _=>"Keep the full White Album 2 dock visible."};
            if(action=="setting:"+Wa2StoryHaptics.Preference)row["detail"]="Feel selected story moments through gentle taps and vibration.";
            if(action=="setting:dock_left_handed")row["detail"]="Move the reading shortcuts closer to your left thumb.";
            if(action=="setting:dock_quick_shortcuts")row["detail"]="Show or hide Quick Save and Quick Load. Regular Save and Load stay available.";
            if(action=="setting:hide_save_previews")row["detail"]="Hide saved screenshots, excerpts, and chapter details.";
            if(action=="setting:hide_character_portraits")row["detail"]="Show or hide character sprites during reading.";
            if(action=="setting:reader_tap_anywhere")row["detail"]="Tap empty space outside the text to continue reading.";
            if(action=="setting:reader_next_swipe")row["detail"]="Swipe across the dialogue to read on.";
            if(action=="setting:reader_backlog_swipe")row["detail"]="Swipe across the dialogue to open the backlog.";
            if(action=="setting:"+Wa2ChapterProgress.Preference && Wa2EngineMain.Engine.ChapterProgress==null)
            {
                row["enabled"]=false;
                row["status"]="A compatible chapter index is required.";
            }
            if(action=="confirm_title")row["detail"]=Wa2EngineMain.Engine.ReplayMode>0?
                "Leave the current replay and return to the gallery.":"Leave the current story and return to the title menu.";
            row["group"]=_extrasCategory switch {
                "Display" when action.StartsWith("setting:portrait_")=>"PORTRAIT POSITION",
                "Display" when action=="native_low_power"=>"POWER",
                "Display"=>"SCREEN SETTING",
                "Reading"=>"TEXT SETTING",
                "Touch" when Wa2PhoneOptions.IsSwipeSetting(action.StartsWith("setting:")?action[8..]:"")=>"READING SWIPES",
                "Touch" when action.StartsWith("setting:dock_")=>"READING DOCK",
                "Touch"=>"INPUT & EFFECTS",
                "System" when action=="native_mix_audio"=>"AUDIO SETTING",
                _=>action is "translations" or "languages"?"LANGUAGE SETTING":action is "resource_diagnostics" or "licenses"?"INFORMATION":"PROGRESS & CONFIRMATIONS"};
            rows.Add(row);
        }
        PresentSharedExtras(new GDict {["title"]="Phone settings",["rows"]=rows,["tabbed"]=true,["activeTab"]=_extrasCategory});
    }
    private void ActivateExtra(GDict row)
    {
        var game=Wa2EngineMain.Engine;
        if(SharedExtras==null || !SharedExtras.Visible || SharedExtras.PageTransitionBusy || SharedExtras.AnimationPlayer.IsPlaying()
            || game==null || game.UiMgr.UiQueue.Count==0 || game.UiMgr.UiQueue.Peek()!=SharedExtras)return;
        try
        {
            string action=row["action"].AsString();
            if(action.StartsWith("phone_original:") && int.TryParse(action[15..],out int original) && original>=0 && original<3){
                SharedExtras.LeaveOptionsPage(()=>{Resume();RestoreSharedMenu();var options=Wa2EngineMain.Engine.UiMgr.OptionsMenu;options.UpdatePage(original);options.RevealPageContent();},original);return;
            }
            if(action.StartsWith("phone_category:"))
            {
                var category=action[15..];
                if(!SharedExtras.IsTabbed || category!=_extrasCategory)OpenSharedPhoneSettings(category);
                return;
            }
            if(action=="edit_hud_layout"){OpenHudEditor();return;}
            if(action=="restore_mobile_defaults")
            {
                game.UiMgr.OpenConfirm("Restore the default settings?","",true,()=>{
                    Wa2PhoneOptions.RestoreMobileDefaults(game.Prefs);
                    game.StopSkip();game.RefreshReadPolicy();
                    PlatformRequest(new GDict {["platformAction"]="native_restore_mobile_defaults"});
                    if(Wa2UiInspection.Enabled)Act("phone_mobile_defaults_restored");
                });
                game.UiMgr.UIConfirm.ConfigureMobileViewport(_screen,_safeArea);
                return;
            }
            var native=PhoneChoices.FirstOrDefault(c=>c.action==action);
            if(native.labels!=null)
            {
                if(IsPowerLocked(action))return;
                var choices=new GArray();int selected=PhonePreference(action);
                for(int n=0;n<native.labels.Length;n++){var option=Row(native.labels[n],$"phone_choice:{action}:{n}");if(n==selected)option["badge"]="Active";choices.Add(option);}
                PresentSharedExtras(new GDict {["title"]=native.title,["rows"]=choices});return;
            }
            if(action.StartsWith("phone_choice:"))
            {
                var parts=action.Split(':');if(parts.Length!=3)return;var spec=PhoneChoices.FirstOrDefault(c=>c.action==parts[1]);
                if(spec.labels==null || IsPowerLocked(parts[1]) || !int.TryParse(parts[2],out int index) || index<0 || index>=spec.labels.Length)return;
                PlatformRequest(new GDict {["platformSelection"]=new GDict {["action"]=parts[1],["index"]=index}});
                // The desktop harness records intent only; iOS acknowledges after
                // applying its existing persisted preference on the main thread.
                if(Wa2UiInspection.Enabled)Act($"phone_applied:{parts[1]}:{index}");return;
            }
            if(row.TryGetValue("kind",out var kind) && kind.AsString()=="option")
            {
                var labels=row["choices"].AsGodotArray();var values=row["values"].AsGodotArray();var choices=new GArray();
                for(int n=0;n<labels.Count;n++){
                    var option=Row(labels[n].AsString(),action+":"+values[n].AsInt32());
                    if(action.StartsWith("setting:") && Wa2EngineMain.Engine.Prefs.GetConfig(action[8..])==values[n].AsInt32())option["badge"]="Active";
                    choices.Add(option);
                }
                PresentSharedExtras(new GDict {["title"]=row["title"],["rows"]=choices});return;
            }
            if(action=="native_import_translation")
            {
                PresentSharedExtras(new GDict {["title"]="Import English patch",["message"]="Choose en.pak or a patch ZIP from Files. The import is checked before it becomes available. Your original game and numbered saves are kept.",
                    ["rows"]=new GArray {Row("Choose patch file","phone_files", "Matching supplementary subtitles are included when present in the ZIP.")}});return;
            }
            if(action is "phone_files" or "native_mao_release")
            {
                PlatformRequest(new GDict {["platformAction"]=action=="phone_files"?"native_import_translation":action});return;
            }
            if(action.StartsWith("setting:") && SharedExtras?.IsTabbed!=true)SharedExtras.Close();
            Act(action,false);
        }
        catch(Exception ex){Present("Unable to complete action",new GArray(),ex.Message);}
    }
}
