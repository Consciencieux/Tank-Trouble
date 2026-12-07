using Godot;
using Microsoft.ML.OnnxRuntime;
using System.IO;
using System.Linq;

public sealed class PolicyModel : IDisposable
{
    public const string Contract="tank-trouble.board699.actions18";
    private readonly InferenceSession session;
    private readonly RunOptions run = new();
    private static readonly string[] Inputs=["board"], Outputs=["actions"];
    public string Name {get;}
    public PolicyModel(byte[] data)
    {
        using var options=new SessionOptions { IntraOpNumThreads=1, InterOpNumThreads=1, ExecutionMode=ExecutionMode.ORT_SEQUENTIAL };
        session=new InferenceSession(data,options);
        try
        {
            Check(session.InputMetadata,"board",BoardObservation.Width);
            Check(session.OutputMetadata,"actions",18);
            var meta=session.ModelMetadata.CustomMetadataMap;
            if(!meta.TryGetValue("contract",out var contract) || contract!=Contract)
                throw new InvalidDataException("Model contract: "+Contract);
            Name=meta.GetValueOrDefault("name","AI");
            Predict(new float[BoardObservation.Width]);
        }
        catch { Dispose(); throw; }
    }
    private static void Check(System.Collections.Generic.IReadOnlyDictionary<string,NodeMetadata> nodes,string name,int width)
    {
        if(nodes.Count!=1 || !nodes.TryGetValue(name,out var node) || node.ElementType!=typeof(float) ||
           node.Dimensions.Length!=2 || (node.Dimensions[0]!=1 && node.Dimensions[0]!=-1) || node.Dimensions[1]!=width)
            throw new InvalidDataException($"{name}: float32[1,{width}]");
    }
    public static byte[] Bytes(string path)
    {
        using var file=Godot.FileAccess.Open(path,Godot.FileAccess.ModeFlags.Read) ?? throw new IOException(path);
        ulong length=file.GetLength();
        if(length==0 || length>16*1024*1024) throw new InvalidDataException("ONNX: 1 byte – 16 MiB");
        return file.GetBuffer((long)length);
    }
    public float[] Predict(float[] board)
    {
        using var input=OrtValue.CreateTensorValueFromMemory(board,new long[]{1,BoardObservation.Width});
        using var result=session.Run(run,Inputs,new[]{input},Outputs);
        var values=result.First().GetTensorDataAsSpan<float>().ToArray();
        if(values.Length!=18 || !values.All(float.IsFinite)) throw new InvalidDataException("Invalid action scores");
        return values;
    }
    public void Dispose(){ session.Dispose(); run.Dispose(); }
}
public sealed class PolicyDriver(BoardObservation observation,Func<float[],int> choose) : IPlayerController
{
    private int tick, action;
    public PlayerCommand Read(float delta)
    {
        bool decision=tick++%4==0;
        if(decision) action=choose(observation.Read());
        return new PlayerCommand(action/6-1,action/2%3-1,decision && action%2==1);
    }
    public static int Greedy(float[] logits) => Array.IndexOf(logits,logits.Max());
}
