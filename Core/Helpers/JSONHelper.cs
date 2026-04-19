using Core.ConfigurationData;
using Newtonsoft.Json;

namespace Core.Helpers
{
    public static class JSONHelper
    {
        public static JSONConfiguration GetConfiguration(string filePath)
        {
            if (File.Exists(filePath))
            {
                string json = File.ReadAllText(filePath);
                return JsonConvert.DeserializeObject<JSONConfiguration>(json) ?? new JSONConfiguration();
            }
            else
            {
                JSONConfiguration jsonObject = new JSONConfiguration();
                string json = JsonConvert.SerializeObject(jsonObject, Formatting.Indented);
                File.WriteAllText(filePath, json);
                return jsonObject;
            }
        }
    }
}
