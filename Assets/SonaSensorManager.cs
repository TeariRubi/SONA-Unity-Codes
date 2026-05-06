using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class SonaSensorManager : MonoBehaviour
{
    [SerializeField] private string dataUrl = "https://sona-data-kelly.s3.us-east-1.amazonaws.com/latest.json";

    [SerializeField] private Renderer sensor1Renderer;
    [SerializeField] private Renderer sensor2Renderer;
    [SerializeField] private Renderer sensor3Renderer;

    [Serializable]
    public class SensorData
    {
        public string sensor_id;
        public float sound_db;
        public float distance_cm;
        public string sound_state;
        public string timestamp;
    }

    // Store last known values so all sensors persist visually
    private float sona1Sound;
    private float sona2Sound;
    private float sona3Sound;

    private void Start()
    {
        Debug.Log("SONA manager started (S3 mode)");
        StartCoroutine(PollData());
    }

    private IEnumerator PollData()
    {
        while (true)
        {
            yield return GetData();
            yield return new WaitForSeconds(1f);
        }
    }

    private IEnumerator GetData()
    {
        UnityWebRequest request = UnityWebRequest.Get(dataUrl);
        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Request failed: " + request.error);
            yield break;
        }

        string json = request.downloadHandler.text;
        Debug.Log("RAW JSON: " + json);

        SensorData data = JsonUtility.FromJson<SensorData>(json);

        if (data == null)
        {
            Debug.LogError("JSON parse failed");
            yield break;
        }

        // 🔥 Update only the sensor that came in
        switch (data.sensor_id)
        {
            case "sona1":
                sona1Sound = data.sound_db;
                break;

            case "sona2":
                sona2Sound = data.sound_db;
                break;

            case "sona3":
                sona3Sound = data.sound_db;
                break;

            default:
                Debug.LogWarning("Unknown sensor: " + data.sensor_id);
                break;
        }

        // ✅ Always apply ALL sensors (so they persist)
        ApplyColor(sensor1Renderer, sona1Sound, "sona1");
        ApplyColor(sensor2Renderer, sona2Sound, "sona2");
        ApplyColor(sensor3Renderer, sona3Sound, "sona3");
    }

    private void ApplyColor(Renderer rend, float sound, string id)
    {
        if (rend == null) return;

        Color color =
            sound < 50f ? Color.green :
            sound < 70f ? Color.yellow :
            Color.red;

        Material mat = rend.material;

        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        else
            mat.color = color;

        Debug.Log($"{id}: {sound} → {color}");
    }
}