using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace ExcelScheduleLink.Revit2024.UI
{
    /// <summary>
    /// User-scope UI preferences (window size, list column widths). Stored as
    /// a tiny key=value text file under %APPDATA%\ExcelScheduleLink — no model
    /// data, no admin rights, and intentionally no JSON library (to avoid
    /// pulling extra DLLs into the Revit process). All operations are
    /// best-effort: a missing or corrupt file simply yields defaults.
    /// Save writes only keys passed through a setter since load or the last
    /// successful save, over the file's current contents, then adopts the
    /// merged file. An instance with no pending keys does not write and keeps
    /// its values. A failed read or write keeps pending keys for a later save.
    /// </summary>
    internal sealed class UiSettings
    {
        private readonly Dictionary<string, string> _values =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _changedKeys =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly string _path;

        private UiSettings(string path)
        {
            _path = path;
        }

        public static string SettingsPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "ExcelScheduleLink", "ui-settings.txt");
            }
        }

        public static UiSettings Load()
        {
            return Load(SettingsPath);
        }

        internal static UiSettings Load(string path)
        {
            UiSettings settings = new UiSettings(path);
            Dictionary<string, string> values;
            if (TryReadValues(path, out values))
            {
                foreach (KeyValuePair<string, string> pair in values)
                {
                    settings._values[pair.Key] = pair.Value;
                }
            }
            return settings;
        }

        public void Save()
        {
            if (_changedKeys.Count == 0)
            {
                return;
            }

            Dictionary<string, string> mergedValues;
            if (!TryReadValues(_path, out mergedValues))
            {
                return;
            }

            foreach (string key in _changedKeys)
            {
                mergedValues[key] = _values[key];
            }

            StringBuilder sb = new StringBuilder();
            foreach (KeyValuePair<string, string> kv in mergedValues)
            {
                sb.Append(kv.Key).Append('=').AppendLine(kv.Value);
            }

            try
            {
                string dir = Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                File.WriteAllText(_path, sb.ToString(), Encoding.UTF8);
            }
            catch (IOException)
            {
                return;
            }
            catch (UnauthorizedAccessException)
            {
                return;
            }

            _values.Clear();
            foreach (KeyValuePair<string, string> pair in mergedValues)
            {
                _values[pair.Key] = pair.Value;
            }
            _changedKeys.Clear();
        }

        private static bool TryReadValues(
            string path, out Dictionary<string, string> values)
        {
            values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    int eq = line.IndexOf('=');
                    if (eq > 0)
                    {
                        values[line.Substring(0, eq).Trim()] =
                            line.Substring(eq + 1).Trim();
                    }
                }
                return true;
            }
            catch (FileNotFoundException)
            {
                return true;
            }
            catch (DirectoryNotFoundException)
            {
                return true;
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        public int GetInt(string key, int fallback)
        {
            string text;
            int value;
            if (_values.TryGetValue(key, out text)
                && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            {
                return value;
            }
            return fallback;
        }

        public void SetInt(string key, int value)
        {
            _values[key] = value.ToString(CultureInfo.InvariantCulture);
            _changedKeys.Add(key);
        }

        public string GetString(string key, string fallback)
        {
            string value;
            return _values.TryGetValue(key, out value) ? value : fallback;
        }

        public void SetString(string key, string value)
        {
            // One preference per line. Paths and worksheet names may contain
            // '=' (the reader splits only on the first one), but line breaks
            // would corrupt the tiny key=value format.
            _values[key] = (value ?? string.Empty).Replace("\r", string.Empty).Replace("\n", string.Empty);
            _changedKeys.Add(key);
        }

        /// <summary>Comma-separated int list, or null when absent/invalid.</summary>
        public int[] GetIntList(string key, int expectedCount)
        {
            string text;
            if (!_values.TryGetValue(key, out text))
            {
                return null;
            }
            string[] parts = text.Split(',');
            if (parts.Length != expectedCount)
            {
                return null;
            }
            int[] result = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                if (!int.TryParse(parts[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out result[i]))
                {
                    return null;
                }
            }
            return result;
        }

        public void SetIntList(string key, IList<int> values)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < values.Count; i++)
            {
                if (i > 0)
                {
                    sb.Append(',');
                }
                sb.Append(values[i].ToString(CultureInfo.InvariantCulture));
            }
            _values[key] = sb.ToString();
            _changedKeys.Add(key);
        }
    }
}
