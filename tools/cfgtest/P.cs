namespace Rah { static class P { static void Main(string[] a) {
	string m = a.Length == 0 ? "" : a[0];
	if (m == "split" || m == "only") System.Console.Write(SingBoxConfig.Build(10801, true, "VPN-Engine-v8.exe", new[] { "chrome.exe", "IDMan.exe" }, new[] { "aparat.com", "digikala.com" }, m == "only"));
	else System.Console.Write(SingBoxConfig.Build(10801, a.Length == 0));
} } }
