namespace Rah { static class P { static void Main(string[] a) {
	string m = a.Length == 0 ? "" : a[0];
	// v0.10.6: قواعد ایران (geoip-ir / geosite-ir) از پوشهٔ engines
	string dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(System.AppContext.BaseDirectory, "../../../../../engines"));
	if (!System.IO.Directory.Exists(dir)) dir = System.IO.Path.GetFullPath("engines");
	SingBoxConfig.RuleDir = dir;
	if (m == "split" || m == "only") System.Console.Write(SingBoxConfig.Build(10801, true, "VPN-Engine-v8.exe", new[] { "chrome.exe", "IDMan.exe" }, new[] { "aparat.com", "digikala.com" }, m == "only"));
	else System.Console.Write(SingBoxConfig.Build(10801, a.Length == 0));
} } }
