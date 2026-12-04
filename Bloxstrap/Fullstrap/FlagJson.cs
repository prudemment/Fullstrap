namespace Bloxstrap.Fullstrap
{
    public static class FlagJson
    {
        private static readonly string[] Prefixes = { "FFlag", "DFFlag", "SFFlag", "FInt", "DFInt", "FString", "DFString", "FLog", "DFLog" };

        public static bool TryParse(string text, out Dictionary<string, string> flags, out string error)
        {
            flags = new();
            error = "";

            string json = text.Trim();

            if (json.Length == 0)
                return true;

            if (!json.StartsWith('{'))
                json = "{" + json;

            if (!json.EndsWith('}'))
                json += "}";

            try
            {
                var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

                using var document = JsonDocument.Parse(json, options);

                if (document.RootElement.ValueKind != JsonValueKind.Object)
                {
                    error = "JSON invalide.";
                    return false;
                }

                var invalid = new List<string>();

                foreach (var property in document.RootElement.EnumerateObject())
                {
                    string? value = property.Value.ValueKind switch
                    {
                        JsonValueKind.String => property.Value.GetString(),
                        JsonValueKind.Number => property.Value.GetRawText(),
                        JsonValueKind.True => "True",
                        JsonValueKind.False => "False",
                        _ => null
                    };

                    if (value is null || !IsValid(property.Name, value))
                        invalid.Add(property.Name);
                    else
                        flags[property.Name] = value;
                }

                if (invalid.Count > 0)
                {
                    error = "Fast flags invalides : " + string.Join(", ", invalid.Take(10)) + (invalid.Count > 10 ? "..." : "");
                    return false;
                }

                return true;
            }
            catch (JsonException ex)
            {
                error = $"JSON invalide (ligne {ex.LineNumber + 1}).";
                return false;
            }
        }

        public static bool IsValid(string name, string value)
        {
            if (!Prefixes.Any(x => name.StartsWith(x, StringComparison.Ordinal)) || !name.All(x => char.IsLetterOrDigit(x) || x == '_'))
                return false;

            if (name.EndsWith("_PlaceFilter") || name.EndsWith("_DataCenterFilter"))
                return Regex.IsMatch(value, "^[^;]*(;[0-9]+)+$");

            if (name.StartsWith("FInt") || name.StartsWith("DFInt"))
                return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);

            if (name.StartsWith("FFlag") || name.StartsWith("DFFlag"))
                return value.Equals("true", StringComparison.OrdinalIgnoreCase) || value.Equals("false", StringComparison.OrdinalIgnoreCase);

            return true;
        }
    }
}
