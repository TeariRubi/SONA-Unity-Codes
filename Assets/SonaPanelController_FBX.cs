using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

public class SonaPanelController_FBX : MonoBehaviour
{
    [SerializeField] private string apiUrl = "https://sona-beta-liard.vercel.app/api/arduino";

    [Header("FBX Root (drag your imported model here)")]
    [SerializeField] private Transform panelRoot;

    private List<Transform> panels = new List<Transform>();
    private List<Vector3> originalPositions = new List<Vector3>(); // ✅ MOVED INSIDE CLASS

    [Header("Movement Settings")]
    [SerializeField] private float minHeight = 0f;
    [SerializeField] private float maxHeight = 2f;
    [SerializeField] private float smoothSpeed = 5f;

    [Serializable]
    public class SensorReading
    {
        public float sound;
        public float distance;
        public long updatedAt;
    }

    [Serializable]
    public class SensorPayload
    {
        public SensorReading sona1;
        public SensorReading sona2;
        public SensorReading sona3;
    }

    [Serializable]
    public class ApiResponse
    {
        public SensorPayload latest;
    }

    private void Start()
    {
        if (panelRoot == null)
        {
            Debug.LogError("Panel root not assigned!");
            return;
        }

        // Collect panels
        foreach (Transform child in panelRoot.GetComponentsInChildren<Transform>())
        {
            if (child != panelRoot)
                panels.Add(child);
        }

        Debug.Log("Panels found: " + panels.Count);

        // Store original positions
        foreach (Transform panel in panels)
        {
            originalPositions.Add(panel.localPosition);
        }

        StartCoroutine(PollSensorData());
    }

    private IEnumerator PollSensorData()
    {
        while (true)
        {
            yield return StartCoroutine(GetSensorData());
            yield return new WaitForSeconds(1f);
        }
    }

    private IEnumerator GetSensorData()
    {
        using UnityWebRequest request = UnityWebRequest.Get(apiUrl);
        request.SetRequestHeader("Accept", "application/json");

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Panel request failed: " + request.error);
            yield break;
        }

        string json = request.downloadHandler.text;
        ApiResponse response = JsonUtility.FromJson<ApiResponse>(json);

        if (response == null || response.latest == null)
        {
            Debug.LogError("Panel data null");
            yield break;
        }

        float sound = response.latest.sona1.sound;

        ApplyMovementToAll(sound);
    }

    private void ApplyMovementToAll(float sound)
    {
        float normalized = Mathf.InverseLerp(0f, 100f, sound);
        float offsetAmount = Mathf.Lerp(0f, 2f, normalized);

        for (int i = 0; i < panels.Count; i++)
        {
            Transform panel = panels[i];
            Vector3 basePos = originalPositions[i];

            float variation = Mathf.Sin(i * 0.3f) * 0.5f;

            Vector3 targetPos = basePos + new Vector3(0, offsetAmount + variation, 0);

            panel.localPosition = Vector3.Lerp(
                panel.localPosition,
                targetPos,
                Time.deltaTime * smoothSpeed
            );
        }
    }
}