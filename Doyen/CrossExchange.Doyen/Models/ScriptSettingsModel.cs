using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace CrossExchange.Doyen.Models
{
    internal class ScriptSettingsModel
    {
        [JsonPropertyName("title")]
        public required string Title { get; set; }
        [JsonPropertyName("description")]
        public required string Description { get; set; }
        [JsonPropertyName("properties")]
        public Dictionary<string, ScriptSettingsPropertyModel> Properties { get; set; } = new Dictionary<string, ScriptSettingsPropertyModel>();
    }

    internal class ScriptSettingsPropertyModel
    {
        [JsonPropertyName("title")]
        public required string Title { get; set; }
        [JsonPropertyName("description")]
        public required string Description { get; set; }
        [JsonPropertyName("type")]
        public required string TypeName { get; set; } // string | number | boolean

        [JsonPropertyName("options")]
        public required string Options { get; set; } // description of accepted input

        [JsonPropertyName("value")]
        public required object Value { get; set; }

        private Type? _derivedType = null;
        [JsonIgnore]
        public Type? DerivedType
        {
            get
            {
                if (_derivedType == null && TypeName != null)
                {
                    switch (TypeName)
                    {
                        case "string":
                            _derivedType = typeof(string);
                            break;
                        case "number":
                            _derivedType = typeof(double);
                            break;
                        case "boolean":
                            _derivedType = typeof(bool);
                            break;
                        case "integer":
                            _derivedType = typeof(int);
                            break;
                    }
                }
                return _derivedType;
            }
        }

        public bool TrySetValueFromString(string input, out string? error)
        {
            error = null;
            try
            {
                switch (TypeName)
                {
                    case "string":
                        Value = input;
                        return true;
                    case "integer":
                        if (int.TryParse(input, out var i))
                        {
                            Value = i;
                            return true;
                        }
                        error = $"Invalid integer: '{input}'";
                        return false;
                    case "number":
                        if (decimal.TryParse(input, out var d))
                        {
                            Value = d;
                            return true;
                        }
                        error = $"Invalid number: '{input}'";
                        return false;
                    case "boolean":
                        if (bool.TryParse(input, out var b))
                        {
                            Value = b;
                            return true;
                        }
                        error = $"Invalid boolean: '{input}'";
                        return false;
                    default:
                        error = $"Unsupported type: '{TypeName}'";
                        return false;
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }
}
