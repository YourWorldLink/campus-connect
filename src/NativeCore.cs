using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory | DllImportSearchPath.System32)]

namespace CampusConnect
{
    internal static class NativeCore
    {
        const string Library = "campus_connect_core.dll";

        [StructLayout(LayoutKind.Sequential)]
        struct DataBlob
        {
            public int Length;
            public IntPtr Data;
        }

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        static extern uint cc_dpapi([In] byte[] input, int length, int decrypt, out DataBlob output);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        static extern void cc_free_dpapi_buffer(IntPtr data, int length);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern uint cc_replace_config(string path, int pathLength, [In] byte[] bytes, int length);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int cc_retry_delay_seconds(int attempt);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int cc_retry_expired(double elapsedSeconds);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int cc_wait_for_startup_wifi(double elapsedSeconds);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int cc_should_connect(int preview, int autostart, int autoConnect, int hasCredentials);

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int cc_should_reconnect(int enabled, int armed, int scope, int consecutiveFailures);

        internal static string ProtectPassword(string password)
        {
            var input = Encoding.UTF8.GetBytes(password);
            return TransformPassword(input, false, Convert.ToBase64String);
        }

        internal static string UnprotectPassword(string encrypted)
        {
            return TransformPassword(Convert.FromBase64String(encrypted), true, Encoding.UTF8.GetString);
        }

        static string TransformPassword(byte[] input, bool decrypt, Func<byte[], string> convert)
        {
            DataBlob output = new DataBlob();
            byte[] plainOrCipher = null;
            try
            {
                uint error = cc_dpapi(input, input.Length, decrypt ? 1 : 0, out output);
                if (error != 0)
                    throw new CryptographicException("Windows 无法处理已保存的密码。", new Win32Exception(unchecked((int)error)));
                plainOrCipher = new byte[output.Length];
                if (output.Length > 0) Marshal.Copy(output.Data, plainOrCipher, 0, output.Length);
                return convert(plainOrCipher);
            }
            finally
            {
                Array.Clear(input, 0, input.Length);
                if (plainOrCipher != null) Array.Clear(plainOrCipher, 0, plainOrCipher.Length);
                if (output.Data != IntPtr.Zero) cc_free_dpapi_buffer(output.Data, output.Length);
            }
        }

        internal static void ReplaceConfig(string path, string json)
        {
            path = Path.GetFullPath(path);
            var bytes = Encoding.UTF8.GetBytes(json);
            uint error = cc_replace_config(path, path.Length, bytes, bytes.Length);
            if (error != 0)
                throw new IOException("无法保存配置文件。", new Win32Exception(unchecked((int)error)));
        }
    }
}
