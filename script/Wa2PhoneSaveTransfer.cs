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
    private const string TransferTitle="Save transfers";
    private sealed record TransferRequest(string Id,string File,bool Import,Control Owner);
    private TransferRequest _pendingSaveTransfer;
    private Wa2SaveTransfer.Draft _incomingSave;
    private (int slot,string fingerprint)? _replaceSave;
    private bool OnTransferPage => _modal!=null && (SharedExtras?.PageTitle==TransferTitle || _voiceOver);

    private static GDict TransferRow(string title,string action,string button,string detail="")
    {
        var row=Row(title,action,detail);
        row["buttonCaption"]=button;
        return row;
    }
    private static string TransferDate(DateTime date)=>date.ToString("yyyy/MM/dd  HH:mm",CultureInfo.InvariantCulture);
    private void ShowTransferPage(GArray rows,string body)=>Present(TransferTitle,rows,body,animateRefresh:true);
    private void ShowTransferHome(string status="")
    {
        _incomingSave=null;
        _replaceSave=null;
        string details="Copy one numbered save using Files. Each file includes its scene image and passage. Gallery unlocks stay on this device.";
        ShowTransferPage(new GArray {
            TransferRow("Import a save","save_transfer:pick","Browse","Choose a compatible Windows .sav or a .wa2save transfer."),
            TransferRow("Export a save","save_transfer:exports","Choose","Select an existing numbered slot.")
        },status.Length==0?details:status);
    }
    private void ShowTransferReview(Wa2EngineMain game)
    {
        if(_incomingSave==null)return;
        var rows=new GArray();
        int free=Enumerable.Range(0,100).FirstOrDefault(i=>!ReaderSaveStore.HasCandidate(game.GameSav.GetSlotPath(i)),-1);
        if(free>=0) rows.Add(TransferRow($"Empty slot {free+1:00}",$"save_transfer:slot:{free}","Import","Use the first available slot."));
        rows.Add(TransferRow("Choose a numbered slot","save_transfer:pages","Choose"));
        rows.Add(TransferRow("Cancel import","save_transfers","Back"));
        ShowTransferPage(rows,"Saved "+TransferDate(_incomingSave.SavedAt)+
            "\nChoose a slot to import this save.");
    }
    private void StartSaveTransfer(Wa2EngineMain game,int? exportSlot=null)
    {
        if(_pendingSaveTransfer!=null || !OnTransferPage)return;
        string id=Guid.NewGuid().ToString("N");
        string folder=Path.Combine(OS.GetCacheDir(),"wa2-transfer-"+id);
        Directory.CreateDirectory(folder);
        string file=Path.Combine(folder,exportSlot is int n?$"White Album 2 Slot {n+1:00}.wa2save":"import.wa2save");
        _pendingSaveTransfer=new TransferRequest(id,file,exportSlot==null,_modal);
        try
        {
            if(exportSlot is int slot)
            {
                string source=game.GameSav.GetReadablePath(slot) ?? throw new InvalidDataException("No readable save remains in this slot.");
                Wa2SaveTransfer.Export(source,file,Wa2GameData.Current.SaveProfile,Wa2Resource.LoadFileBuffer);
            }
            else {_incomingSave=null;_replaceSave=null;}
            PlatformRequest(new GDict {
                ["platformAction"]=exportSlot==null?"native_import_save":"native_export_save",
                ["request"]=id,["path"]=file,["limit"]=Wa2SaveTransfer.FileLimit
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
            if(!OnTransferPage || request.Owner!=_modal || game==null)return;
            if(command[2]=="cancel")return;
            if(command[2]!="done")
            {
                ShowTransferHome(request.Import?"Could not read the file from Files.":"Could not export the file to Files.");
                return;
            }
            if(request.Import)
            {
                var data=Wa2GameData.Current;
                _incomingSave=Wa2SaveTransfer.Review(request.File,data.SaveProfile,Wa2Resource.LoadFileBuffer,
                    data.IsSpecialContents?null:name=>Wa2Resource.FileDic.ContainsKey(name.ToLowerInvariant()));
                ShowTransferReview(game);
            }
            else
            {
                game.SoundMgr.PlaySysSe(Wa2Resource.GetSeStream(9015));
                ShowTransferHome("Save exported.");
            }
        }
        catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            ShowTransferHome(ex is InvalidDataException?ex.Message:"The transfer file could not be read.");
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
                case "pick": StartSaveTransfer(game);break;
                case "exports":
                    var saved=new GArray(Enumerable.Range(0,100).Where(i=>ReaderSaveStore.HasCandidate(game.GameSav.GetSlotPath(i)))
                        .Select(i=>Variant.From(TransferRow($"Slot {i+1:00}",$"save_transfer:export:{i}","Export"))));
                    saved.Add(TransferRow("Save transfers","save_transfers","Back"));
                    ShowTransferPage(saved,saved.Count==1?"There are no numbered saves to export.":"Choose a numbered save to export to Files.");
                    break;
                case "export" when index>=0: StartSaveTransfer(game,index);break;
                case "review": _replaceSave=null;ShowTransferReview(game);break;
                case "pages" when _incomingSave!=null:
                    var pages=new GArray(Enumerable.Range(0,10).Select(i=>Variant.From(
                        TransferRow($"Slots {i*10+1:00} to {i*10+10:00}",$"save_transfer:page:{i}","View"))));
                    pages.Add(TransferRow("Import review","save_transfer:review","Back"));
                    ShowTransferPage(pages,"Choose a group of slots.");
                    break;
                case "page" when _incomingSave!=null && index is >=0 and <10:
                    var slots=new GArray(Enumerable.Range(index*10,10).Select(i=>{
                        bool occupied=ReaderSaveStore.HasCandidate(game.GameSav.GetSlotPath(i));
                        return Variant.From(TransferRow($"Slot {i+1:00}",$"save_transfer:slot:{i}",occupied?"Review":"Import",occupied?"In use":"Empty"));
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
                            TransferRow($"Replace slot {index+1:00}",$"save_transfer:replace:{index}","Replace"),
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
            if(_incomingSave!=null)
                ShowTransferPage(new GArray {TransferRow("Choose a slot again","save_transfer:review","Back")},details);
            else ShowTransferHome(details);
        }
        return true;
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
