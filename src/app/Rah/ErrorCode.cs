using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Net.Sockets;
using System.Text;

namespace Rah;

internal static class ErrorCode
{
	public const string WarpNotInstalled = "RAH-E1001";

	public const string ManagedMdmPresent = "RAH-E1002";

	public const string ReparsePointBlocked = "RAH-E1003";

	public const string LegacyTunnelInstalled = "RAH-E1004";

	public const string InstanceAlreadyRunning = "RAH-E1005";

	public const string StartupFatalError = "RAH-E1006";

	public const string WintunDriverError = "RAH-E1007";

	public const string SingBoxBinaryMissing = "RAH-E1008";

	public const string AetherBinaryMissing = "RAH-E1009";

	public const string NonPersonalAccount = "RAH-E2001";

	public const string RegistrationFailed = "RAH-E2002";

	public const string PersonalCheckFailed = "RAH-E2003";

	public const string SettingsReadFailed = "RAH-E2004";

	public const string ModeSetRejected = "RAH-E2005";

	public const string ProtocolSetRejected = "RAH-E2006";

	public const string ProtocolMismatch = "RAH-E2007";

	public const string EndpointSetRejected = "RAH-E2008";

	public const string EndpointResetFailed = "RAH-E2009";

	public const string ConnectRejected = "RAH-E2010";

	public const string DisconnectRejected = "RAH-E2011";

	public const string DisconnectUnconfirmed = "RAH-E2012";

	public const string StateNotReady = "RAH-E2013";

	public const string CliTimeout = "RAH-E2014";

	public const string CliIncompleteOutput = "RAH-E2015";

	public const string CliProcessError = "RAH-E2016";

	public const string SingBoxTunFailed = "RAH-E2017";

	public const string FallbackChainExhausted = "RAH-E2018";

	public const string TunnelAdapterMissing = "RAH-E3001";

	public const string TunnelDnsFailed = "RAH-E3002";

	public const string ServiceNotConnected = "RAH-E3003";

	public const string StateChangedMidTest = "RAH-E3004";

	public const string UnderlayChanged = "RAH-E3005";

	public const string TunnelReadyTimeout = "RAH-E3006";

	public const string MasqueReadyTimeout = "RAH-E3007";

	public const string ScanStopUnconfirmed = "RAH-E3008";

	public const string SmartConnectExhausted = "RAH-E3009";

	public const string WarpExitUnverified = "RAH-E3010";

	public const string ForeignExitUnverified = "RAH-E3011";

	public const string NoBaseIpv6 = "RAH-E4001";

	public const string NoNat64Selected = "RAH-E4002";

	public const string Nat64RoutesExhausted = "RAH-E4003";

	public const string NoValidIngressFound = "RAH-E4004";

	public const string TooManyIngressInputs = "RAH-E4005";

	public const string InvalidIngressIpv4 = "RAH-E4006";

	public const string InvalidNat64Prefix = "RAH-E4007";

	public const string InvalidCountryCode = "RAH-E4008";

	public const string InvalidGatewayName = "RAH-E4009";

	public const string GatewayBookFull = "RAH-E4010";

	public const string DuplicateGatewayPrefix = "RAH-E4011";

	public const string GatewayNotFound = "RAH-E4012";

	public const string InvalidGatewayBookFile = "RAH-E4013";

	public const string GatewayBookIoError = "RAH-E4014";

	public const string UpdateCheckFailed = "RAH-E5001";

	public const string UpdateManifestInvalid = "RAH-E5002";

	public const string VersionDeprecated = "RAH-E5003";

	public const string InvalidEndpointUrl = "RAH-E5004";

	public const string ReleaseCheckFailed = "RAH-E5005";

	public const string ReleaseFeedInvalid = "RAH-E5006";

	public const string UnhandledError = "RAH-E5099";

	public const string RoutingRuleInvalid = "RAH-E6001";

	public const string RoutingApplyFailed = "RAH-E6002";

	private static readonly HashSet<string> AllCodes = new HashSet<string>(StringComparer.Ordinal)
	{
		"RAH-E1001", "RAH-E1002", "RAH-E1003", "RAH-E1004", "RAH-E1005", "RAH-E1006", "RAH-E1007", "RAH-E1008", "RAH-E1009",
		"RAH-E2001", "RAH-E2002", "RAH-E2003", "RAH-E2004", "RAH-E2005", "RAH-E2006", "RAH-E2007", "RAH-E2008", "RAH-E2009",
		"RAH-E2010", "RAH-E2011", "RAH-E2012", "RAH-E2013", "RAH-E2014", "RAH-E2015", "RAH-E2016", "RAH-E2017", "RAH-E2018",
		"RAH-E3001", "RAH-E3002", "RAH-E3003", "RAH-E3004", "RAH-E3005", "RAH-E3006", "RAH-E3007", "RAH-E3008", "RAH-E3009",
		"RAH-E3010", "RAH-E3011", "RAH-E4001", "RAH-E4002", "RAH-E4003", "RAH-E4004", "RAH-E4005", "RAH-E4006", "RAH-E4007",
		"RAH-E4008", "RAH-E4009", "RAH-E4010", "RAH-E4011", "RAH-E4012", "RAH-E4013", "RAH-E4014", "RAH-E5001", "RAH-E5002",
		"RAH-E5003", "RAH-E5004", "RAH-E5005", "RAH-E5006", "RAH-E5099", "RAH-E6001", "RAH-E6002"
	};

	internal static bool IsKnown(string code)
	{
		if (!string.IsNullOrEmpty(code))
		{
			return AllCodes.Contains(code);
		}
		return false;
	}

	internal static Notice Classify(Exception ex, string defaultCode = "RAH-E5099", string defaultMessage = null)
	{
		if (ex is Notice result)
		{
			return result;
		}
		if (ex is Win32Exception || ex is UnauthorizedAccessException)
		{
			return new Notice("RAH-E2016", defaultMessage ?? "ارتباط با سرویس یا کلاینت رسمی WARP ممکن نشد؛ وضعیت دسترسی را بررسی کنید.");
		}
		if (ex is DecoderFallbackException)
		{
			return new Notice("RAH-E4013", defaultMessage ?? "قالب متنی فایل پیکربندی معتبر نیست.");
		}
		if (ex is IOException)
		{
			return new Notice((defaultCode == "RAH-E4014") ? "RAH-E4014" : "RAH-E2016", defaultMessage ?? "خطای خواندن یا نوشتن در ارتباط با سرویس یا فایل رخ داد.");
		}
		if (ex is SocketException)
		{
			return new Notice("RAH-E3002", defaultMessage ?? "ارتباط شبکه\u200cای در مسیر تونل برقرار نشد.");
		}
		return new Notice(IsKnown(defaultCode) ? defaultCode : "RAH-E5099", defaultMessage ?? "خطای پیش\u200cبینی\u200cنشده در اجرای عملیات رخ داد.");
	}
}
