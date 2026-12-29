using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Collections.Generic;

namespace Vibeport {
    // Only fixed labels and numeric counters leave the capture thread.
    internal sealed class Counters {
        internal int Unmeasured,Capacity,Released;
        static readonly int count=Enum.GetValues(typeof(Transport)).Length;
        readonly int[] seen=new int[count],sent=new int[count];
        internal void Capture(Transport t){Interlocked.Increment(ref seen[(int)t]);}
        internal void Decoy(Transport t){Interlocked.Increment(ref sent[(int)t]);}
        internal string RemoteSummary;
        internal string Summary(){
            if(RemoteSummary!=null)return RemoteSummary;
            var text=new StringBuilder();
            for(int i=0;i<count;i++)text.AppendLine(((Transport)i)+" captured="+Volatile.Read(ref seen[i])+
                " decoy="+Volatile.Read(ref sent[i]));
            text.AppendLine("noSample="+Volatile.Read(ref Unmeasured)+" capacityLimit="+Volatile.Read(ref Capacity)+
                " idleReleased="+Volatile.Read(ref Released));
            return text.ToString();
        }
    }
    internal sealed class Diag {
        internal volatile bool Enabled=true;
        readonly List<string> rows=new List<string>();
        readonly bool[] attempted=new bool[Routes.Targets.Length];
        int firstPassed,firstCount;
        string baseline;
        string savedPath;
        DateTime savedTime;
        readonly DateTime started=DateTime.UtcNow;
        string context="";
        internal void Context(bool tcpPreference,int checkNumber){
            context="tcpPreference="+(tcpPreference?"on":"off")+" check="+checkNumber;
        }
        internal void Record(int target,Transport mode,int? code,string result,CheckPhase phase=CheckPhase.Standard){
            if(!Enabled)return;
            // Never accept free-form curl data, addresses, URLs or response bodies.
            string status=result=="OK"?"ok":result=="sertifika"?"certificate":result=="süre"?"timeout":
                result=="iptal"?"cancelled":result=="içerik"?"content":result=="istemci"?"client":
                result=="WS-yanıt"?"ws-response":result=="WS-bağlantı"?"ws-connect":
                result=="DNS"?"dns":result=="TCP"?"tcp":result=="TLS"?"tls":
                result.StartsWith("HTTP-",StringComparison.Ordinal)?"http":"failed";
            string family=result.Contains("·v4")?" v4":result.Contains("·v6")?" v6":"";
            lock(rows){
                if(!attempted[target]){
                    attempted[target]=true;firstCount++;
                    if(result=="OK")firstPassed++;
                }
                if(rows.Count<192)rows.Add("test="+(target+1)+" kind="+Routes.Targets[target].Kind+" mode="+mode+" curl="+
                (code.HasValue?code.Value.ToString():"-")+" result="+status+family+" phase="+phase);
            }
        }
        internal string RemoteReport;
        internal string Report(Counters counters,int passed,int send,int fallback,int errors,int pairs){
            var text=new StringBuilder();
            text.AppendLine( "vibeport "+Updates.Current+"   "+started.ToString("u"));
            if(context.Length>0)text.AppendLine(context);
            text.AppendLine("passed="+passed+"/"+Routes.Targets.Length+" sendFailures="+send+
                " dnsFallback="+fallback+" errors="+errors+" joined="+pairs);
            lock(rows){
                text.AppendLine("firstAttempt="+firstPassed+"/"+attempted.Length+" recorded="+firstCount);
                foreach(string row in rows)text.AppendLine(row);
            }
            if(baseline!=null)text.AppendLine("At check completion").Append(baseline);
            text.AppendLine("Session totals   "+DateTime.UtcNow.ToString("u")).Append(counters.Summary());
            return text.ToString();
        }
        internal void Refresh(Engine engine,int passed){
            // Do not recreate a moved/deleted report or overwrite one edited after the check.
            try{
                if(!Enabled || savedPath==null || !File.Exists(savedPath) || File.GetLastWriteTimeUtc(savedPath)!=savedTime)return;
                if(baseline!=engine.Counts.Summary())Save(engine,passed);
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
        internal bool Save(Engine e,int passed){
            return Write(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),e.Counts,
                passed,e.SendFailures,e.Resolver.Fallback,e.Errors,e.Joined);
        }
        internal bool Write(string folder,Counters counts,int passed,int send,int fallback,int errors,int pairs){
            try{
                if(!Enabled || String.IsNullOrEmpty(folder))return false;
                string target=Path.Combine(folder,"vibeport-tani.txt");
                bool existed=File.Exists(target);
                if(existed){
                    if((File.GetAttributes(target)&FileAttributes.ReparsePoint)!=0)return false;
                    using(var existing=new StreamReader(target)){
                        if(existing.BaseStream.Length>1048576)return false;
                        string header=existing.ReadLine()??"";
                        if(!System.Text.RegularExpressions.Regex.IsMatch(header,@"^vibeport [0-9]+(?:\.[0-9]+){2,3}   [0-9]{4}-[0-9]{2}-[0-9]{2} [0-9]{2}:[0-9]{2}:[0-9]{2}Z$"))return false;
                        string row=existing.ReadLine()??"";
                        if(row.StartsWith("tcpPreference=",StringComparison.Ordinal))row=existing.ReadLine()??"";
                        if(!row.StartsWith("passed=",StringComparison.Ordinal) || !row.Contains(" sendFailures="))return false;
                    }
                }
                string temp=Path.Combine(folder,".vibeport-"+Guid.NewGuid().ToString("N")+".tmp");
                string report=RemoteReport??Report(counts,passed,send,fallback,errors,pairs);
                bool created=false;
                try{
                    using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                        created=true;
                        using(var writer=new StreamWriter(output,new UTF8Encoding(true)))writer.Write(report);
                    }
                    if(!Enabled)return false;
                    if(existed)File.Replace(temp,target,null);
                    else File.Move(temp,target);
                    created=false;
                }finally{if(created)File.Delete(temp);}
                if(baseline==null)baseline=counts.Summary();
                savedPath=target;savedTime=File.GetLastWriteTimeUtc(target);
                return true;
            }catch{return false;}
        }
    }
}
