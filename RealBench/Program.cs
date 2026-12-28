using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

if(args.Length!=4) throw new ArgumentException("version, data directory, input, output");
string version=typeof(Engine).Assembly.GetName().Version!.ToString(3);
if(version!=args[0]) throw new InvalidDataException(version);
var timer=Stopwatch.StartNew();
var engine=new Engine(args[1]);
using var proc=Process.GetCurrentProcess();
using var output=new StreamWriter(new FileStream(args[3],FileMode.CreateNew),new UTF8Encoding(false));
int n=0;
string Run(string line) {
    string original=JsonSerializer.Deserialize<string>(line)!;
    var buffer=new StringBuilder(original.Length+16);
    var session=new Session(engine);
    var profile=new Profile {Pad=true};
    long now=0;
    foreach(var c in original+" "){
        now+=100;
        buffer.Append(c);
        if(c=='\n'){
#if WITH_TOPICS
            session.NewLine(profile,now,true);
#else
            session.Clear();
#endif
            continue;
        }
        var change=session.Type(c,profile,now,true);
        if(change==null) continue;
        int offset=buffer.Length-change.Before.Length;
        if(offset<0 || buffer.ToString(offset,change.Before.Length)!=change.Before)
            throw new InvalidDataException("Mismatched change boundary");
        buffer.Length=offset;
        buffer.Append(change.After);
    }
    if(buffer.Length==0 || buffer[^1]!=' ') throw new InvalidDataException("Missing delimiter");
    buffer.Length--;
    string text=buffer.ToString();
    return text==original ? "null" : JsonSerializer.Serialize(text);
}
foreach(var part in File.ReadLines(args[2]).Chunk(512)){
    var rows=part.AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(Run).ToArray();
    foreach(string row in rows) output.WriteLine(row);
    n+=rows.Length;
    if(n%25600==0) {
        output.Flush();
        Console.WriteLine($"{n} {timer.Elapsed.TotalSeconds:F2}s");
    }
}
output.Flush();
Console.WriteLine(JsonSerializer.Serialize(new{version,records=n,seconds=timer.Elapsed.TotalSeconds,
    cpuSeconds=proc.TotalProcessorTime.TotalSeconds,peakBytes=proc.PeakWorkingSet64}));
