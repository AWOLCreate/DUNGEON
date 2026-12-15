using System;
using System.Net.Sockets;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

// One ordered stream per player. Never block Unity on a slow reader or a partial frame.
internal sealed class PartyLink : IDisposable
{
    readonly TcpClient socket;
    public long Bytes {get;private set;}
    readonly byte[] header=new byte[4];
    byte[] body;
    int received;
    readonly int limit;
    bool compressed;
#if DEVELOPMENT_BUILD
    internal static float simulatedHalfTrip;
    readonly System.Collections.Generic.Queue<(float time,object value)> delayed=new();
#endif
    Task writing=Task.CompletedTask;
    public int id, acknowledged,sent,preset;
    public float echo;
    public string name;
    public bool ready;
    public float deadline=Time.realtimeSinceStartup+12;
    public NetworkTraveller pawn;
    public readonly System.Collections.Generic.List<DungeonParty.Sound> backlog=new();
    public System.Collections.Generic.List<LootItemData> pack=new();
    public int[] levels=new int[5];
    public int gold, hp=100, max=100;
    public float bonus;
    public bool Busy=>!writing.IsCompleted;
    public PartyLink(TcpClient client,int slot)
    {
        socket=client;
        socket.NoDelay=true;
        id=slot;
        limit=slot==0?2097152:2048;
    }
    public void Send<T>(T value)
    {
        if(Busy)throw new InvalidOperationException("Connection too slow");
        writing.GetAwaiter().GetResult();
        var json=JsonUtility.ToJson(value);
        byte[] frame=new byte[4+Encoding.UTF8.GetByteCount(json)];
        bool zip=id!=0 && frame.Length>1500;
        Encoding.UTF8.GetBytes(json,0,json.Length,frame,4);
        // Only server snapshots can use compression. Negative length marks a deflated frame.
        if(zip)
        {
            using var output=new MemoryStream();
            output.Position=4;
            using(var encoder=new DeflateStream(output,System.IO.Compression.CompressionLevel.Fastest,true))
                encoder.Write(frame,4,frame.Length-4);
            frame=output.ToArray();
        }
        BitConverter.GetBytes((frame.Length-4)*(zip?-1:1)).CopyTo(frame,0);
        Bytes+=frame.Length;
        writing=socket.GetStream().WriteAsync(frame,0,frame.Length);
    }
    public bool Read<T>(out T value) where T:class
    {
        #if DEVELOPMENT_BUILD
        if(simulatedHalfTrip>0)
        {
            if(delayed.Count<32 && ReadImmediate<T>(out var incoming))
                delayed.Enqueue((Time.realtimeSinceStartup+simulatedHalfTrip,incoming));
            if(delayed.Count>0 && delayed.Peek().time<=Time.realtimeSinceStartup)
            {
                value=(T)delayed.Dequeue().value;
                return true;
            }
            value=null;return false;
        }
#endif
        return ReadImmediate(out value);
    }
    bool ReadImmediate<T>(out T value) where T:class
    {
        value=null;
        if(Time.realtimeSinceStartup>deadline)throw new TimeoutException();
        if(writing.IsFaulted)writing.GetAwaiter().GetResult();
        while(socket.Available>0)
        {
            var part=body??header;
            int count=socket.GetStream().Read(part,received,Math.Min(socket.Available,part.Length-received));
            if(count==0)throw new SocketException();
            received+=count;
            if(received<part.Length)continue;
            received=0;
            if(body==null)
            {
                int size=BitConverter.ToInt32(header,0);
                compressed=size<0 && id==0;
                if(compressed)size=-size;
                if(size<=0 || size>limit)throw new FormatException();
                body=new byte[size];
                continue;
            }
            if(compressed)
            {
                using var decoder=new DeflateStream(new MemoryStream(body),CompressionMode.Decompress);
                using var output=new MemoryStream();
                var block=new byte[8192];
                int n;
                while((n=decoder.Read(block,0,block.Length))!=0)
                {
                    if(output.Length+n>limit)throw new InvalidDataException();
                    output.Write(block,0,n);
                }
                body=output.ToArray();
            }
            value=JsonUtility.FromJson<T>(Encoding.UTF8.GetString(body))??throw new FormatException();
            body=null;
            deadline=Time.realtimeSinceStartup+40;
            return true;
        }
        if(socket.Client.Poll(0,SelectMode.SelectRead) && socket.Available==0)
            throw new EndOfStreamException("Peer closed the session.");
        return false;
    }
    public void Dispose()=>socket.Close();
}
