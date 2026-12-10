using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CrossExchange.Doyen.Models
{
    internal class TypeJsonConverter : JsonConverter<Type>
    {
        public override Type Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            string? typeName = reader.GetString();
            if (typeName == null) throw new ArgumentNullException();
            return Type.GetType(typeName) ?? throw new Exception("Type name could not be parsed");
        }

        public override void Write(Utf8JsonWriter writer, Type value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.AssemblyQualifiedName);
        }
    }
}
