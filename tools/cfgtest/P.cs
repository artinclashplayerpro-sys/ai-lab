namespace Rah { static class P { static void Main(string[] a){
 var b=new SingBoxConfigBuilder("127.0.0.1",10801);
 if(a.Length>0){ b.AddDirectProcess("telegram.exe"); b.AddProxyProcess("chrome.exe"); b.AddDirectDomain("digikala.com"); b.AddProxyDomain(".google.com"); b.SetTunInterface("RahVPN","172.19.0.1/30",1400);}
 System.Console.Write(b.BuildJson()); } } }
