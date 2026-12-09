using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;

namespace Rah;

internal static class ProcessTcpEndpointInspector
{
	private struct MibTcpRowOwnerPid
	{
		public uint State;

		public uint LocalAddr;

		public uint LocalPort;

		public uint RemoteAddr;

		public uint RemotePort;

		public uint OwningPid;
	}

	private const int AfInet = 2;

	private const int TcpTableOwnerPidConnections = 4;

	[DllImport("iphlpapi.dll", SetLastError = true)]
	private static extern uint GetExtendedTcpTable(IntPtr pTcpTable, ref int dwOutBufLen, bool sort, int ipVersion, int tblClass, uint reserved = 0u);

	internal static string[] DiscoverRemoteIpv4Endpoints(string[] appEntries)
	{
		if (appEntries == null || appEntries.Length == 0 || Environment.OSVersion.Platform != PlatformID.Win32NT)
		{
			return Array.Empty<string>();
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		string[] array = appEntries;
		for (int i = 0; i < array.Length; i++)
		{
			string fileNameWithoutExtension = Path.GetFileNameWithoutExtension((array[i] ?? "").Trim().Trim(new char[1] { '"' }));
			if (!string.IsNullOrWhiteSpace(fileNameWithoutExtension))
			{
				hashSet.Add(fileNameWithoutExtension.Trim());
			}
		}
		if (hashSet.Count == 0)
		{
			return Array.Empty<string>();
		}
		HashSet<uint> hashSet2 = new HashSet<uint>();
		try
		{
			Process[] processes = Process.GetProcesses();
			foreach (Process process in processes)
			{
				try
				{
					if (hashSet.Contains(process.ProcessName))
					{
						hashSet2.Add((uint)process.Id);
					}
				}
				catch
				{
				}
				finally
				{
					process.Dispose();
				}
			}
		}
		catch
		{
			array = Array.Empty<string>();
			goto IL_020a;
		}
		if (hashSet2.Count == 0)
		{
			return Array.Empty<string>();
		}
		HashSet<string> hashSet3 = new HashSet<string>(StringComparer.Ordinal);
		int dwOutBufLen = 0;
		GetExtendedTcpTable(IntPtr.Zero, ref dwOutBufLen, sort: false, 2, 4);
		if (dwOutBufLen <= 0 || dwOutBufLen > 4194304)
		{
			return Array.Empty<string>();
		}
		IntPtr intPtr = Marshal.AllocHGlobal(dwOutBufLen);
		try
		{
			if (GetExtendedTcpTable(intPtr, ref dwOutBufLen, sort: false, 2, 4) != 0)
			{
				array = Array.Empty<string>();
				goto IL_020a;
			}
			int num = Marshal.ReadInt32(intPtr);
			IntPtr intPtr2 = IntPtr.Add(intPtr, 4);
			int offset = Marshal.SizeOf(typeof(MibTcpRowOwnerPid));
			for (int j = 0; j < num; j++)
			{
				if (hashSet3.Count >= 32)
				{
					break;
				}
				MibTcpRowOwnerPid mibTcpRowOwnerPid = (MibTcpRowOwnerPid)Marshal.PtrToStructure(intPtr2, typeof(MibTcpRowOwnerPid));
				intPtr2 = IntPtr.Add(intPtr2, offset);
				if (hashSet2.Contains(mibTcpRowOwnerPid.OwningPid) && mibTcpRowOwnerPid.RemoteAddr != 0)
				{
					IPAddress iPAddress = new IPAddress(mibTcpRowOwnerPid.RemoteAddr);
					if (WarpTrace.PublicIp(iPAddress) && !WarpPolicy.Ingress(iPAddress))
					{
						hashSet3.Add(iPAddress.ToString());
					}
				}
			}
		}
		catch
		{
		}
		finally
		{
			Marshal.FreeHGlobal(intPtr);
		}
		return hashSet3.ToArray();
		IL_020a:
		return array;
	}
}
