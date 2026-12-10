using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CrossExchange.Crypto.Json
{
    public class DecimalStringConverter : JsonConverter<decimal>
    {
        public override decimal Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options
        )
        {
            string? value = reader.GetString();
            if (
                reader.TokenType == JsonTokenType.String
                && decimal.TryParse(value, out decimal result)
            )
            {
                return result;
            }
            else if (string.IsNullOrEmpty(value))
            {
                return 0m;
            }
            return reader.GetDecimal(); // Fallback if it's a normal number
        }

        public override void Write(
            Utf8JsonWriter writer,
            decimal value,
            JsonSerializerOptions options
        )
        {
            writer.WriteStringValue(value.ToString());
        }
    }

    public class IntegerStringConverter : JsonConverter<int>
    {
        public override int Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options
        )
        {
            if (
                reader.TokenType == JsonTokenType.String
                && int.TryParse(reader.GetString(), out int result)
            )
            {
                return result;
            }
            return reader.GetInt32(); // Fallback if it's a normal number
        }

        public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.ToString());
        }
    }

    public class LongStringDateConverter : JsonConverter<DateTimeOffset>
    {
        public override DateTimeOffset Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options
        )
        {
            if (
                reader.TokenType == JsonTokenType.String
                && long.TryParse(reader.GetString(), out long result)
            )
            {
                return DateTimeOffset.FromUnixTimeMilliseconds(result);
            }
            return DateTimeOffset.MinValue;
        }

        public override void Write(
            Utf8JsonWriter writer,
            DateTimeOffset value,
            JsonSerializerOptions options
        )
        {
            writer.WriteStringValue(value.ToString());
        }
    }

    public class LongStringConverter : JsonConverter<long>
    {
        public override long Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options
        )
        {
            if (
                reader.TokenType == JsonTokenType.String
                && long.TryParse(reader.GetString(), out long result)
            )
            {
                return result;
            }
            return reader.GetInt64(); // Fallback if it's a normal number
        }

        public override void Write(Utf8JsonWriter writer, long value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.ToString());
        }
    }
}
