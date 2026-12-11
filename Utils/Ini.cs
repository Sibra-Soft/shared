using System.Globalization;
using System.Text;

namespace Shared.Utils
{
    internal sealed class Ini
    {
        private readonly Dictionary<string, Dictionary<string, string>> sections = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        public static Ini Load(string path)
        {
            var ini = new Ini();
            try
            {
                using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
                using var reader = new StreamReader(file, Encoding.Default);
                string section = "";
                string raw;

                while ((raw = reader.ReadLine()) != null)
                {
                    string line = raw.Trim();
                    if (line.StartsWith("[") && line.EndsWith("]"))
                        section = line.Substring(1, line.Length - 2);
                    else if (!line.StartsWith(";") && line.IndexOf('=') > 0)
                    {
                        int split = line.IndexOf('=');
                        ini.Set(section, line.Substring(0, split).Trim(), line.Substring(split + 1));
                    }
                }
            }
            catch (FileNotFoundException)
            {
                // A new installation can start with an empty INI file.
            }
            return ini;
        }

        public IEnumerable<int> NumberedSections()
        {
            var indexes = new List<int>();
            foreach (string section in sections.Keys)
            {
                int index;
                if (int.TryParse(section, NumberStyles.None, CultureInfo.InvariantCulture, out index) &&
                    index > 0 && section == index.ToString(CultureInfo.InvariantCulture))
                    indexes.Add(index);
            }
            return indexes;
        }

        public string Get(string section, string key, string fallback = "")
        {
            Dictionary<string, string> entries;
            string value;
            return sections.TryGetValue(section, out entries) && entries.TryGetValue(key, out value)
                ? value : fallback;
        }

        public void Set(string section, string key, string value)
        {
            Dictionary<string, string> entries;
            if (!sections.TryGetValue(section, out entries))
            {
                entries = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                sections.Add(section, entries);
            }
            entries[key] = value;
        }

        public void Save(string path)
        {
            var output = new StringBuilder();

            foreach (var section in sections)
            {
                output.AppendLine("[" + section.Key + "]");
                foreach (var entry in section.Value)
                    output.AppendLine(entry.Key + "=" + entry.Value);
                output.AppendLine();
            }

            AtomicFile.Write(path, output.ToString());
        }
    }

    internal static class AtomicFile
    {
        public static void Write(string path, string content)
        {
            string temporary = path + ".tmp";

            byte[] data = Encoding.UTF8.GetPreamble();

            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(data, 0, data.Length);
                data = Encoding.UTF8.GetBytes(content);
                stream.Write(data, 0, data.Length);
                stream.Flush(true);
            }

            if (File.Exists(path))
            {
                File.Replace(temporary, path, null);
            }
            else
            {
                File.Move(temporary, path);
            }    
        }
    }
}
