using System;
using System.Diagnostics.Tracing;
using System.Threading;
using System.IO;
sealed class NetAudit:EventListener {
 int count;
 protected override void OnEventSourceCreated(EventSource s){
  if(s.Name is "System.Net.Http" or "System.Net.Sockets" or "System.Net.NameResolution" or "System.Net.Security")EnableEvents(s,EventLevel.Informational);
 }
 protected override void OnEventWritten(EventWrittenEventArgs e){Interlocked.Increment(ref count);}
 public void Report(string mode)=>File.AppendAllText("artifacts/managed-network.txt",mode+" events="+count+Environment.NewLine);
}
