using System;

namespace Rah
{
	/// <summary>
	/// Represents the result of a connection attempt.
	/// </summary>
	internal class ConnectionResult
	{
		/// <summary>
		/// Whether the connection was successful and verified.
		/// </summary>
		public bool Success { get; set; }

		/// <summary>
		/// The protocol mode that was successfully connected (may differ from requested in fallback scenarios).
		/// </summary>
		public ProtocolMode? Mode { get; set; }

		/// <summary>
		/// The active DNS server address used by the TUN interface.
		/// </summary>
		public string ActiveDns { get; set; }

		/// <summary>
		/// Error message if connection failed.
		/// </summary>
		public string ErrorMessage { get; set; }

		/// <summary>
		/// Network generation identifier at time of connection.
		/// </summary>
		public int Generation { get; set; }

		/// <summary>
		/// Whether this was a foreign/NAT64 connection.
		/// </summary>
		public bool IsForeign { get; set; }
	}
}
