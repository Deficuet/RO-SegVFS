using Newtonsoft.Json;
using System.Text;

namespace ROSegVFS.Utils
{
    public static class JsonUtils
    {
        public static T DeserializeLargeFile<T>(string filePath)
        {
            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 4096, useAsync: true);
            using var jsonReader = new JsonTextReader(new StreamReader(stream, Encoding.UTF8));
            var deserializer = new JsonSerializer();
            var obj = deserializer.Deserialize<T>(jsonReader);
            return obj == null ? throw new JsonException($"Failed to deserialize JSON from file: {filePath}") : obj;
        }
    }
}
