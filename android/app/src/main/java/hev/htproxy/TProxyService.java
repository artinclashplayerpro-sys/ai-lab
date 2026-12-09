package hev.htproxy;

/** JNI binding for hev-socks5-tunnel 2.9.3 (natives registered to hev/htproxy/TProxyService). */
public final class TProxyService {
    public static native void TProxyStartService(String configPath, int fd);
    public static native void TProxyStopService();
    public static native long[] TProxyGetStats();

    static { System.loadLibrary("hev-socks5-tunnel"); }
}
