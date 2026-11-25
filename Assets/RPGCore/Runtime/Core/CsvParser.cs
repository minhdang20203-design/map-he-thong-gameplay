using System.Collections.Generic;
using System.Text;

namespace RPGCore
{
    /// <summary>
    /// RFC-4180 compliant CSV parser supporting quoted fields, embedded commas,
    /// escaped double-quotes (""), and multiline field values.
    /// Shared by Runtime and Editor CSV Importers.
    /// </summary>
    public static class CsvParser
    {
        public static List<List<string>> Parse(string csvText)
        {
            List<List<string>> rows = new List<List<string>>();
            if (string.IsNullOrEmpty(csvText))
            {
                return rows;
            }

            List<string> currentRow = new List<string>();
            StringBuilder field = new StringBuilder();
            bool inQuotes = false;
            int i = 0;
            int len = csvText.Length;

            // Strip UTF-8 BOM if present
            if (len > 0 && csvText[0] == '\uFEFF')
            {
                i = 1;
            }

            while (i < len)
            {
                char c = csvText[i];

                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < len && csvText[i + 1] == '"')
                        {
                            field.Append('"');
                            i += 2;
                        }
                        else
                        {
                            inQuotes = false;
                            i++;
                        }
                    }
                    else
                    {
                        field.Append(c);
                        i++;
                    }
                }
                else
                {
                    if (c == '"' && field.Length == 0)
                    {
                        inQuotes = true;
                        i++;
                    }
                    else if (c == ',')
                    {
                        currentRow.Add(field.ToString());
                        field.Length = 0;
                        i++;
                    }
                    else if (c == '\r' || c == '\n')
                    {
                        currentRow.Add(field.ToString());
                        field.Length = 0;

                        if (!IsEmptyRow(currentRow))
                        {
                            rows.Add(currentRow);
                        }
                        currentRow = new List<string>();

                        if (c == '\r' && i + 1 < len && csvText[i + 1] == '\n')
                        {
                            i += 2;
                        }
                        else
                        {
                            i++;
                        }
                    }
                    else
                    {
                        field.Append(c);
                        i++;
                    }
                }
            }

            if (field.Length > 0 || currentRow.Count > 0)
            {
                currentRow.Add(field.ToString());
                if (!IsEmptyRow(currentRow))
                {
                    rows.Add(currentRow);
                }
            }

            return rows;
        }

        public static List<Dictionary<string, string>> ParseWithHeaders(string csvText)
        {
            List<Dictionary<string, string>> result = new List<Dictionary<string, string>>();
            List<List<string>> raw = Parse(csvText);
            if (raw.Count < 2)
            {
                return result;
            }

            List<string> headers = raw[0];
            for (int r = 1; r < raw.Count; r++)
            {
                List<string> row = raw[r];
                Dictionary<string, string> dict = new Dictionary<string, string>();
                for (int c = 0; c < headers.Count; c++)
                {
                    string key = headers[c] != null ? headers[c].Trim() : string.Empty;
                    if (string.IsNullOrEmpty(key))
                    {
                        continue;
                    }
                    string val = c < row.Count ? row[c] : string.Empty;
                    dict[key] = val;
                }
                result.Add(dict);
            }
            return result;
        }

        private static bool IsEmptyRow(List<string> row)
        {
            for (int i = 0; i < row.Count; i++)
            {
                if (!string.IsNullOrEmpty(row[i]))
                {
                    return false;
                }
            }
            return true;
        }
    }
}
