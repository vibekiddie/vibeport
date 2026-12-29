using System;
using System.IO;
using System.Security.Principal;
using Microsoft.Win32;

namespace Vibeport {
    // Installed edition only. Never elevate the client or modify machine-wide startup policy.
    internal static class UserSignIn {
        internal const int Priority=4;
        const string Run=@"Software\Microsoft\Windows\CurrentVersion\Run";
        const string Value="vibeport";
        static readonly string App=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"vibeport","vibeport.exe");
        static string Command {get{return "\""+App+"\" --login";}}
        internal static string Xml(string exe,string user,bool portable){
            Func<string,string> escape=System.Security.SecurityElement.Escape;
            string uid=escape(user);
            return "<?xml version=\"1.0\" encoding=\"UTF-16\"?>"+
                "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">"+
                "<Triggers><LogonTrigger><UserId>"+uid+"</UserId></LogonTrigger></Triggers>"+
                "<Principals><Principal id=\"a\"><UserId>"+uid+"</UserId><LogonType>InteractiveToken</LogonType><RunLevel>"+
                (portable?"HighestAvailable":"LeastPrivilege")+"</RunLevel></Principal></Principals>"+
                "<Settings><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>"+
                "<ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Priority>"+Priority+"</Priority></Settings>"+
                "<Actions Context=\"a\"><Exec><Command>"+escape(exe)+"</Command><Arguments>--login</Arguments></Exec></Actions></Task>";
        }
        internal static bool OwnTask(string xml,string path,bool installed){
            if(String.IsNullOrEmpty(xml)||String.IsNullOrEmpty(path))return false;
            try{
                var doc=new System.Xml.XmlDocument{XmlResolver=null};
                using(var reader=System.Xml.XmlReader.Create(new StringReader(xml),new System.Xml.XmlReaderSettings{
                    DtdProcessing=System.Xml.DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=262144})){
                    doc.Load(reader);
                }
                var ns=new System.Xml.XmlNamespaceManager(doc.NameTable);
                ns.AddNamespace("t","http://schemas.microsoft.com/windows/2004/02/mit/task");
                var actions=doc.SelectNodes("/t:Task/t:Actions/*",ns);
                if(actions.Count!=1 || actions[0].LocalName!="Exec" || actions[0].NamespaceURI!=ns.LookupNamespace("t")
                    || actions[0].SelectNodes("*",ns).Count!=2)return false;
                var triggers=doc.SelectNodes("/t:Task/t:Triggers/*",ns);
                var owners=doc.SelectNodes("/t:Task/t:Principals/t:Principal/t:UserId",ns);
                var logons=doc.SelectNodes("/t:Task/t:Triggers/t:LogonTrigger/t:UserId",ns);
                if(triggers.Count!=1 || owners.Count!=1 || logons.Count!=1)return false;
                using(var user=System.Security.Principal.WindowsIdentity.GetCurrent()){
                    foreach(string value in new[]{owners[0].InnerText,logons[0].InnerText})
                        if(!String.Equals(value,user.Name,StringComparison.OrdinalIgnoreCase)
                           && !String.Equals(value,user.User.Value,StringComparison.OrdinalIgnoreCase))return false;
                }
                if(installed){
                    var level=doc.SelectSingleNode("/t:Task/t:Principals/t:Principal/t:RunLevel",ns);
                    var type=doc.SelectSingleNode("/t:Task/t:Principals/t:Principal/t:LogonType",ns);
                    if((level!=null&&level.InnerText!="LeastPrivilege")||type==null||type.InnerText!="InteractiveToken")return false;
                }
                var cmd=actions[0].SelectSingleNode("t:Command",ns);
                var args=actions[0].SelectSingleNode("t:Arguments",ns);
                return cmd!=null && args!=null && args.InnerText=="--login" &&
                    String.Equals(cmd.InnerText,path,StringComparison.OrdinalIgnoreCase);
            }catch(System.Xml.XmlException){return false;}
        }
        static bool Matches(object item){return String.Equals(item as string,Command,StringComparison.OrdinalIgnoreCase);}
        internal static bool Standard {
            get{using(var k=Registry.CurrentUser.OpenSubKey(Run))return k!=null&&Matches(k.GetValue(Value));}
        }
        static string Sid {get{using(var u=WindowsIdentity.GetCurrent())return u.User.Value;}}
        static string Name {get{return "vibeport - "+Sid;}}
        static dynamic Folder(){
            dynamic service=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service",true));
            service.Connect();
            return service.GetFolder("\\");
        }
        static object Read(object folder){
            dynamic task;
            try{task=((dynamic)folder).GetTask(Name);}
            catch(Exception ex){if(ex.HResult==unchecked((int)0x80070002))return null;throw;}
            if(!OwnTask((string)task.Xml,App,true))throw new IOException("Başka bir başlangıç kaydı var.");
            return task;
        }
        internal static bool Early {
            get{
                try{dynamic task=Read(Folder());return task!=null&&(bool)task.Enabled;}
                catch(Exception){return false;}
            }
        }
        internal static void RemoveEarly(){
            dynamic root=Folder();
            if(Read(root)!=null)root.DeleteTask(Name,0);
        }
        // Add and verify the replacement before retiring the existing registration.
        internal static void SwitchMode(bool targetExists,Action create,Func<bool> verified,Action retire,Action undo){
            if(!targetExists)create();
            try{
                if(!verified())throw new IOException("Başlangıç kaydı doğrulanamadı.");
                retire();
            }catch{
                if(!targetExists)undo();
                throw;
            }
        }
        internal static void Change(bool early,bool enabling=false){
            using(var k=Registry.CurrentUser.CreateSubKey(Run)){
                object old=k.GetValue(Value);
                if(old!=null&&!Matches(old))throw new IOException("Başka bir başlangıç kaydı var.");
                dynamic root=Folder();
                dynamic previous=Read(root);
                if(early){
                    if(previous!=null)throw new IOException("Başlangıç görevi zaten var.");
                    // TASK_CREATE only, TASK_LOGON_INTERACTIVE_TOKEN, no stored password.
                    if(old==null&&!enabling)throw new IOException("Windows ile başlat kapalı.");
                    SwitchMode(false,()=>root.RegisterTask(Name,Xml(App,Sid,false),2,Sid,null,3,null),
                        ()=>{
                            dynamic current=Read(root);
                            return current!=null&&(bool)current.Enabled&&(int)current.Definition.Settings.Priority==Priority;
                        },()=>{
                            if(old==null){
                                if(k.GetValue(Value)!=null)throw new IOException("Başlangıç kaydı değişti.");
                                return;
                            }
                            if(!Matches(k.GetValue(Value)))throw new IOException("Başlangıç kaydı değişti.");
                            k.DeleteValue(Value);
                        },RemoveEarly);
                }else{
                    SwitchMode(old!=null,()=>k.SetValue(Value,Command,RegistryValueKind.String),
                        ()=>Matches(k.GetValue(Value)),()=>{if(previous!=null)RemoveEarly();},
                        ()=>{if(Matches(k.GetValue(Value)))k.DeleteValue(Value,false);});
                }
            }
        }
    }
}
