// SPDX-License-Identifier: Apache-2.0
using Godot;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using GDict=Godot.Collections.Dictionary;
using GArray=Godot.Collections.Array;

public partial class Wa2PhoneUi
{
    internal const string TransferTitle="Save transfers";
    private enum TransferKind { ImportSlot, ExportSlot, ImportProgress, ExportProgress }
    private sealed record TransferRequest(string Id,string File,TransferKind Kind,Control Owner,Wa2GlobalProgress Profile)
    {
        public bool Import => Kind is TransferKind.ImportSlot or TransferKind.ImportProgress;
        public bool Progress => Kind is TransferKind.ImportProgress or TransferKind.ExportProgress;
    }
    private static readonly Wa2ProgressTransfer ProgressFiles = new(
        Wa2Def.CgSlot.SelectMany(group=>group), Wa2Def.BgmSlot, Wa2Def.SceneSlots.Select(scene=>scene.Item5));
    private TransferRequest _pendingSaveTransfer;
    private Wa2SaveTransfer.Draft _incomingSave;
    private (Wa2GlobalProgress Profile,byte[] Data)? _incomingProgress;
    private Wa2GlobalProgress _pendingProgressReset;
    private Wa2EngineMain _pendingFactoryReset;
    private (int slot,string fingerprint)? _replaceSave;
    private bool OnTransferPage => _modal!=null && (SharedExtras?.PageTitle==TransferTitle || _voiceOver);
    private static bool CanTransferProgress(Wa2EngineMain game) =>
        game?.SysSav!=null && Wa2GameData.Current?.IsSpecialContents==false;

    private static GDict TransferRow(string title,string action,string button,string detail="",string group="")
    {
        var row=Row(title,action,detail);
        row["buttonCaption"]=button;
        if(group.Length>0)row["group"]=group;
        return row;
    }
    private static string TransferDate(DateTime date)=>date.ToString("yyyy/MM/dd  HH:mm",CultureInfo.InvariantCulture);
    private static string SlotLabel(int slot)=>Wa2MenuText.Local($"Slot {slot+1:00}",$"スロット {slot+1:00}");
    private void ShowTransferPage(GArray rows,string body)=>Present(TransferTitle,rows,body,animateRefresh:true);
    private void ShowTransferHome(string status="")
    {
        _incomingSave=null;
        _replaceSave=null;
        _incomingProgress=null;
        _pendingProgressReset=null;
        _pendingFactoryReset=null;
        string importDetail=Wa2GameData.Current?.IsSpecialContents==true
            ? Wa2MenuText.Local("Choose a mobile save exported from this Special Contents translation.",
                "同じスペシャルコンテンツの翻訳から書き出したモバイル版のセーブを選んでください。")
            : "Choose a Windows save or a mobile export.";
        var rows=new GArray {
            TransferRow("Import a save","save_transfer:pick","Browse",importDetail,"Numbered saves"),
            TransferRow("Export a save","save_transfer:exports","Choose","Copy an existing numbered slot.","Numbered saves")
        };
        if(CanTransferProgress(Wa2EngineMain.Engine))
        {
            const string progress="Gallery & progress";
            rows.Add(TransferRow("Import Sys.sav","save_transfer:progress-import","Browse","Add unlocks and clears from a Windows file.",progress));
            rows.Add(TransferRow("Export Sys.sav","save_transfer:progress-export","Export","Copy this profile’s unlocks and clears.",progress));
            rows.Add(TransferRow("Reset progress","save_transfer:progress-reset","Reset","Clear this profile’s unlocks and clears.",progress));
        }
        if(_launcher!=null && (IsNativeMobile || Wa2UiInspection.Enabled))
            rows.Add(TransferRow("Reset all app data","save_transfer:factory-reset","Reset","Erase all saves, progress and settings for every profile.","All profiles"));
        ShowTransferPage(rows,status);
    }
    private void ShowTransferReview(Wa2EngineMain game)
    {
        if(_incomingSave==null)return;
        var rows=new GArray();
        int free=Enumerable.Range(0,100).FirstOrDefault(i=>!ReaderSaveStore.HasCandidate(game.GameSav.GetSlotPath(i)),-1);
        if(free>=0) rows.Add(TransferRow(Wa2MenuText.Local($"Empty slot {free+1:00}",$"空きスロット {free+1:00}"),$"save_transfer:slot:{free}","Import","Use the first available slot."));
        rows.Add(TransferRow("Choose a numbered slot","save_transfer:pages","Choose"));
        rows.Add(TransferRow("Cancel import","save_transfers","Back"));
        ShowTransferPage(rows,Wa2MenuText.Local("Saved ","セーブ日時 ")+TransferDate(_incomingSave.SavedAt)+
            "\nChoose a slot to import this save.");
    }
    private void StartSaveTransfer(Wa2EngineMain game,TransferKind kind,int exportSlot=0)
    {
        if(_pendingSaveTransfer!=null || !OnTransferPage)return;
        string id=Guid.NewGuid().ToString("N");
        string folder=Path.Combine(OS.GetCacheDir(),"wa2-transfer-"+id);
        Directory.CreateDirectory(folder);
        string filename=kind switch {
            TransferKind.ExportSlot=>$"White Album 2 Slot {exportSlot+1:00}.sav",
            TransferKind.ExportProgress=>"Sys.sav",
            _=>"import.sav"
        };
        string file=Path.Combine(folder,filename);
        var request=new TransferRequest(id,file,kind,_modal,game.SysSav);
        _pendingSaveTransfer=request;
        try
        {
            if(kind==TransferKind.ExportSlot)
            {
                string source=game.GameSav.GetReadablePath(exportSlot) ?? throw new InvalidDataException("No readable save remains in this slot.");
                Wa2SaveTransfer.Export(source,file,Wa2GameData.Current.SaveProfile,Wa2Resource.LoadFileBuffer);
            }
            else if(kind==TransferKind.ExportProgress)ProgressFiles.Export(game.SysSav,file);
            else {_incomingSave=null;_replaceSave=null;_incomingProgress=null;}
            PlatformRequest(new GDict {
                ["platformAction"]=request.Import?"native_import_save":"native_export_save",
                ["request"]=id,["path"]=file,["limit"]=request.Progress?Wa2ProgressTransfer.WindowsSize:Wa2SaveTransfer.FileLimit
            });
        }
        catch
        {
            DeleteTransferRequest(_pendingSaveTransfer);
            _pendingSaveTransfer=null;
            throw;
        }
    }
    private static void DeleteTransferRequest(TransferRequest request)
    {
        if(request==null)return;
        try {File.Delete(request.File);Directory.Delete(Path.GetDirectoryName(request.File));}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException)
        { GD.PushWarning("Could not remove the disposable save transfer file."); }
    }
    private void FinishSaveTransfer(string[] command,Wa2EngineMain game)
    {
        var request=_pendingSaveTransfer;
        if(command.Length!=4 || request==null || command[3]!=request.Id)return;
        _pendingSaveTransfer=null;
        try
        {
            if(!OnTransferPage || request.Owner!=_modal || game==null || request.Profile!=game.SysSav)return;
            if(command[2]=="cancel")return;
            if(command[2]!="done")
            {
                string message=request.Import?"Could not read the file from Files.":"Could not export the file to Files.";
                ShowTransferHome(message);
                return;
            }
            if(request.Kind==TransferKind.ImportProgress)
            {
                if(!CanTransferProgress(game))return;
                var imported=ProgressFiles.ReadWindowsFile(request.File);
                _incomingProgress=(game.SysSav,imported);
                ShowProgressReview(game,imported);
            }
            else if(request.Import)
            {
                var data=Wa2GameData.Current;
                _incomingSave=Wa2SaveTransfer.Review(request.File,data.SaveProfile,Wa2Resource.LoadFileBuffer,
                    data.IsSpecialContents?null:name=>Wa2Resource.FileDic.ContainsKey(name.ToLowerInvariant()));
                ShowTransferReview(game);
            }
            else
            {
                game.SoundMgr.PlaySysSe(Wa2Resource.GetSeStream(9015));
                ShowTransferHome(request.Progress?"Sys.sav exported.":"Save exported.");
            }
        }
        catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            string message=ex is InvalidDataException?ex.Message:"The transfer file could not be read.";
            ShowTransferHome(message);
        }
        finally {DeleteTransferRequest(request);}
    }
    private bool ActOnSaveTransfer(string command,Wa2EngineMain game)
    {
        if(command=="save_transfers")
        {
            if(game!=null && Wa2GameData.Current!=null)ShowTransferHome();
            return true;
        }
        if(!command.StartsWith("save_transfer:",StringComparison.Ordinal))return false;
        string[] parts=command.Split(':');
        if(parts.Length>=2 && parts[1]=="file"){FinishSaveTransfer(parts,game);return true;}
        if(game==null || !OnTransferPage || _pendingSaveTransfer!=null)return true;
        string action=parts[1];
        int index=parts.Length==3 && int.TryParse(parts[2],out int parsed) && parsed is >=0 and <100 ? parsed : -1;
        try
        {
            switch(action)
            {
                case "pick": StartSaveTransfer(game,TransferKind.ImportSlot);break;
                case "exports":
                    var saved=new GArray(Enumerable.Range(0,100).Where(i=>ReaderSaveStore.HasCandidate(game.GameSav.GetSlotPath(i)))
                        .Select(i=>Variant.From(TransferRow(SlotLabel(i),$"save_transfer:export:{i}","Export"))));
                    saved.Add(TransferRow("Save transfers","save_transfers","Back"));
                    ShowTransferPage(saved,saved.Count==1?"There are no numbered saves to export.":"Choose a numbered save to export to Files.");
                    break;
                case "export" when index>=0: StartSaveTransfer(game,TransferKind.ExportSlot,index);break;
                case "progress-import" when CanTransferProgress(game):StartSaveTransfer(game,TransferKind.ImportProgress);break;
                case "progress-export" when CanTransferProgress(game):StartSaveTransfer(game,TransferKind.ExportProgress);break;
                case "progress-merge" when CanTransferProgress(game) && _incomingProgress is {} incoming && incoming.Profile==game.SysSav:
                    var merged=ProgressFiles.Merge(game.SysSav,incoming.Data);
                    ProgressChanged(game,merged.Any?ProgressSummary(merged)+" added.":"This file has no new unlocks or clear records.");
                    break;
                case "progress-reset" when CanTransferProgress(game):ConfirmProgressReset(game);break;
                case "progress-reset-confirm" when _voiceOver && CanTransferProgress(game) && _pendingProgressReset==game.SysSav:
                    ResetTransferredProgress(game);break;
                case "factory-reset" when _launcher!=null && !_reloading:
                    ConfirmFactoryReset(game);break;
                case "factory-reset-confirm" when _voiceOver && _pendingFactoryReset==game:
                    RunFactoryReset(game);break;
                case "review": _replaceSave=null;ShowTransferReview(game);break;
                case "pages" when _incomingSave!=null:
                    var pages=new GArray(Enumerable.Range(0,10).Select(i=>Variant.From(
                        TransferRow(Wa2MenuText.Local($"Slots {i*10+1:00} to {i*10+10:00}",$"スロット {i*10+1:00} ～ {i*10+10:00}"),
                            $"save_transfer:page:{i}","View"))));
                    pages.Add(TransferRow("Import review","save_transfer:review","Back"));
                    ShowTransferPage(pages,"Choose a group of slots.");
                    break;
                case "page" when _incomingSave!=null && index is >=0 and <10:
                    var slots=new GArray(Enumerable.Range(index*10,10).Select(i=>{
                        bool occupied=ReaderSaveStore.HasCandidate(game.GameSav.GetSlotPath(i));
                        return Variant.From(TransferRow(SlotLabel(i),$"save_transfer:slot:{i}",occupied?"Review":"Import",occupied?"In use":"Empty"));
                    }));
                    slots.Add(TransferRow("Slot groups","save_transfer:pages","Back"));
                    ShowTransferPage(slots,"Choose a destination. Replacing an existing save requires confirmation.");
                    break;
                case "slot" when _incomingSave!=null && index>=0:
                    var stamp=Wa2SaveTransfer.Fingerprint(game.GameSav.GetSlotPath(index));
                    if(stamp.Length==0)PlaceTransfer(game,index,stamp);
                    else
                    {
                        _replaceSave=(index,stamp);
                        ShowTransferPage(new GArray {
                            TransferRow(Wa2MenuText.Local($"Replace slot {index+1:00}",$"スロット {index+1:00} を上書き"),$"save_transfer:replace:{index}","Replace"),
                            TransferRow("Keep this slot","save_transfer:review","Back")
                        },"Replace this save? The previous valid save will be kept as a recovery copy. Your story will stay where it is.");
                    }
                    break;
                case "replace" when _incomingSave!=null && _replaceSave is { } target && target.slot==index:
                    _replaceSave=null;
                    PlaceTransfer(game,index,target.fingerprint);
                    break;
            }
        }
        catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            _replaceSave=null;
            string details=ex is InvalidDataException?ex.Message:"The save file could not be transferred. Try again or choose another slot.";
            if(action.StartsWith("progress-",StringComparison.Ordinal))
                ShowTransferHome(ex is InvalidDataException?ex.Message:"Could not update gallery and ending progress.");
            else if(_incomingSave!=null)
                ShowTransferPage(new GArray {TransferRow("Choose a slot again","save_transfer:review","Back")},details);
            else ShowTransferHome(details);
        }
        return true;
    }

    private static string ProgressSummary(Wa2ProgressTransfer.Changes changes) =>
        $"{changes.Gallery} gallery {(changes.Gallery==1?"item":"items")} and " +
        $"{changes.Records} story {(changes.Records==1?"record":"records")}";

    private void ShowProgressReview(Wa2EngineMain game,byte[] incoming)
    {
        var changes=ProgressFiles.Review(game.SysSav,incoming);
        var rows=new GArray();
        if(changes.Any)rows.Add(TransferRow("Add to this profile","save_transfer:progress-merge","Merge"));
        rows.Add(TransferRow(changes.Any?"Cancel import":TransferTitle,"save_transfers","Back"));
        ShowTransferPage(rows,changes.Any?ProgressSummary(changes)+" to add. Your existing mobile progress is kept.":
            "This file has no new unlocks or clear records.");
    }

    private void ConfirmProgressReset(Wa2EngineMain game)
    {
        const string prompt="Reset gallery and ending progress?\nSave slots and read history are kept.";
        var profile=game.SysSav;
        if(_voiceOver)
        {
            _pendingProgressReset=profile;
            ShowTransferPage(new GArray {
                TransferRow("Confirm reset","save_transfer:progress-reset-confirm","Reset"),
                TransferRow("Cancel","save_transfers","Back")
            },prompt);
            return;
        }
        var owner=_modal;
        game.UiMgr.OpenConfirm(prompt.Replace("\n","\\n"),"",true,()=>{
            if(owner==_modal && game==Wa2EngineMain.Engine && profile==game.SysSav)ResetTransferredProgress(game);
        });
        game.UiMgr.UIConfirm.ConfigureMobileViewport(_screen,_safeArea);
    }

    private void ResetTransferredProgress(Wa2EngineMain game)
    {
        try
        {
            ProgressFiles.Reset(game.SysSav);
            ProgressChanged(game,"Gallery and ending progress reset.");
        }
        catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException)
        { ShowTransferHome("Could not reset progress. Try again."); }
    }

    private void ConfirmFactoryReset(Wa2EngineMain game)
    {
        const string prompt="Erase all saves, progress and settings?\nAll profiles will reset. Imported game files are kept.";
        if(_voiceOver)
        {
            _pendingFactoryReset=game;
            ShowTransferPage(new GArray {
                TransferRow("Erase all app data","save_transfer:factory-reset-confirm","Erase"),
                TransferRow("Cancel","save_transfers","Back")
            },prompt);
            return;
        }
        var owner=_modal;
        game.UiMgr.OpenConfirm(prompt.Replace("\n","\\n"),"",true,()=>{
            if(owner==_modal && OnTransferPage && game==Wa2EngineMain.Engine)RunFactoryReset(game);
        });
        game.UiMgr.UIConfirm.ConfigureMobileViewport(_screen,_safeArea);
    }

    private void RunFactoryReset(Wa2EngineMain game)
    {
        _pendingFactoryReset=null;
        Callable.From(()=>{if(game==Wa2EngineMain.Engine)_=ReturnToGameSetup(game,factoryReset:true);}).CallDeferred();
    }

    private void ProgressChanged(Wa2EngineMain game,string status)
    {
        if(game.State==Wa2EngineMain.GameState.TITLE)game.UiMgr.TitleMenu.RefreshProgression();
        game.SoundMgr.PlaySysSe(Wa2Resource.GetSeStream(9015));
        ShowTransferHome(status);
    }
    private void PlaceTransfer(Wa2EngineMain game,int slot,string fingerprint)
    {
        Wa2SaveTransfer.Place(game.GameSav.GetSlotPath(slot),_incomingSave,fingerprint);
        game.SoundMgr.PlaySysSe(Wa2Resource.GetSeStream(9015));
        ShowTransferHome($"Save imported into slot {slot+1:00}. Open Load to read it.");
    }
#if DEBUG
    internal (string Id,string Path) InspectedFileRequest=>
        (_pendingSaveTransfer?.Id,_pendingSaveTransfer?.File);
    internal void CompleteInspectedFileRequest(string result,string id)
    {
        if(Wa2UiInspection.Enabled)Act($"save_transfer:file:{result}:{id}",false);
    }
#endif
}
