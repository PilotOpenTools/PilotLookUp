using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace PilotLookUp.Update
{
    internal static class FileUtil
    {
        /// <summary>Запись через временный файл: параллельный клиент Pilot (общая папка LocalAppData) не прочитает половину файла.</summary>
        public static void WriteAllTextAtomic(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(temp, text, new UTF8Encoding(false));
            try
            {
                if (File.Exists(path))
                    File.Replace(temp, path, null);
                else
                    File.Move(temp, path);
            }
            catch
            {
                try { File.Delete(temp); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                throw;
            }
        }

        public static string Sha256Hex(byte[] data)
        {
            using (var sha = SHA256.Create())
                return ToHex(sha.ComputeHash(data));
        }

        public static string ToHex(byte[] bytes)
        {
            var text = new StringBuilder(bytes.Length * 2);
            foreach (var b in bytes)
                text.Append(b.ToString("x2"));
            return text.ToString();
        }
    }
}
