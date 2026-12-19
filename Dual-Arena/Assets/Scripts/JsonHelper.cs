using UnityEngine;

public static class JsonHelper
{
    public static T[] FromJson<T>(string json)
    {
        if (string.IsNullOrEmpty(json) || json.Trim() == "[]")
            return new T[0];

        string newJson = "{ \"array\": " + json + "}";
        Wrapper<T> wrapper = JsonUtility.FromJson<Wrapper<T>>(newJson);
        return (wrapper != null && wrapper.array != null) ? wrapper.array : new T[0];
    }

    [System.Serializable]
    private class Wrapper<T>
    {
        public T[] array = null;
    }
}
