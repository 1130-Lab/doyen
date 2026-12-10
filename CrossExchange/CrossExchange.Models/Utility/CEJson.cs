using System.Text.Json;

namespace CrossExchange.Models.Utility
{
    public class CEJson
    {
        public static JsonSerializerOptions SerializerOptions = new JsonSerializerOptions()
        {
            WriteIndented = true,
        };

        public static string CreateJsonStringAfterValue(
            string json,
            string fieldName,
            string? endFieldName = null,
            int offset = 0
        )
        {
            var (index, value) = FindStringValueInJson(json, fieldName, offset);
            if (index < 0 || value == null)
                return string.Empty;
            int startIndex = offset + index + value.Length + 1; // +1 for the colon
            if (startIndex >= json.Length)
                return string.Empty;
            if (endFieldName == null)
            {
                return "{" + json.Substring(startIndex - 1 - fieldName.Length - 2).TrimStart();
            }
            else
            {
                var (endIndex, _) = FindStringValueInJson(json, endFieldName, startIndex);
                if (endIndex < 0)
                    return string.Empty;
                int actualEndIndex = startIndex + endIndex - 1 - fieldName.Length - 2; // -1 to include the comma before endFieldName and +2 for the quotes around endFieldName
                if (actualEndIndex <= startIndex || actualEndIndex > json.Length)
                    return string.Empty;
                return "{" + json.Substring(startIndex, actualEndIndex - startIndex).TrimEnd();
            }
        }

        public static (int index, string? value) FindStringValueInJson(
            string json,
            string fieldName,
            int offset = 0,
            bool fromEnd = false
        )
        {
            ReadOnlySpan<char> span = json.AsSpan().Slice(offset);

            // look for the property name including quotes to avoid extra checks
            ReadOnlySpan<char> quotedKey = fieldName.AsSpan();
            int keyPos = fromEnd ? span.LastIndexOf(quotedKey) : span.IndexOf(quotedKey);
            if (keyPos < 0)
                return (-1, null);

            // slice after the key to find the ':' and the value
            ReadOnlySpan<char> afterKey = span.Slice(keyPos + quotedKey.Length);

            // find the colon (:) that separates name and value
            int colonPos = afterKey.IndexOf(':');
            if (colonPos < 0)
                return (-1, null);

            // slice after the colon and trim leading whitespace
            ReadOnlySpan<char> afterColon = afterKey.Slice(colonPos + 1).TrimStart();

            // If the value is a JSON string, it will start with a quote
            if (!afterColon.IsEmpty && afterColon[0] == '"')
            {
                // find closing quote
                ReadOnlySpan<char> valueArea = afterColon.Slice(1); // skip opening quote
                int endQuote = valueArea.IndexOf('"');
                if (endQuote < 0)
                    return (-1, null);

                ReadOnlySpan<char> valueSpan = valueArea.Slice(0, endQuote);
                // allocate only once for the extracted value string
                return (keyPos + colonPos + 2, valueSpan.ToString());
            }
            else
            {
                // value is non-string (number, boolean, null) — find end by comma or brace
                int end = ValueEndIndex(afterColon);
                ReadOnlySpan<char> valueSpan = afterColon.Slice(0, end).Trim();
                return (keyPos + colonPos + 1, valueSpan.ToString());
            }
        }

        private static int ValueEndIndex(ReadOnlySpan<char> s)
        {
            // find first comma or closing brace (or end of span)
            int comma = s.IndexOf(',');
            int brace = s.IndexOf('}');
            if (comma < 0 && brace < 0)
                return s.Length;
            if (comma < 0)
                return brace;
            if (brace < 0)
                return comma;
            return Math.Min(comma, brace);
        }
    }
}
