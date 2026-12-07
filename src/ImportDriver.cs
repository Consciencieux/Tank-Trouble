using Godot;
using System.IO;
using System.Security.Cryptography;

public partial class App
{
    private void ImportDriver(int seat)
    {
        var dialog=new FileDialog
        {
            Title=T("IMPORT_DRIVER"), FileMode=FileDialog.FileModeEnum.OpenFile,
            Access=FileDialog.AccessEnum.Filesystem, Filters=["*.onnx ; ONNX"],
            UseNativeDialog=true
        };
        AddChild(dialog);
        dialog.Canceled+=dialog.QueueFree;
        dialog.FileSelected+=path=>
        {
            try
            {
                byte[] data=PolicyModel.Bytes(path);
                using var model=new PolicyModel(data);
                string directory=ProjectSettings.GlobalizePath("user://models");
                Directory.CreateDirectory(directory);
                string filename=Convert.ToHexString(SHA256.HashData(data))+".onnx";
                string temp=Path.Combine(directory,Guid.NewGuid()+".tmp");
                try { File.WriteAllBytes(temp,data); File.Move(temp,Path.Combine(directory,filename),true); }
                finally { File.Delete(temp); }
                modelPaths[seat]="user://models/"+filename;
                modelNames[seat]=model.Name=="AI"?Path.GetFileNameWithoutExtension(path):model.Name;
                Lobby();
            }
            catch(Exception error) { lobbyNote.Text=T("MODEL_ERROR")+" "+error.Message; }
            dialog.QueueFree();
        };
        dialog.PopupCentered(new Vector2I(760,490));
    }
}
