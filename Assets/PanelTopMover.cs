using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

public class PanelTopMover : MonoBehaviour
{
    [SerializeField] private string dataUrl = "https://sona-data-kelly.s3.us-east-1.amazonaws.com/latest.json";

    [Header("Motion Settings")]
    [SerializeField] private float maxLift = 0.05f;
    [SerializeField] private float maxRotation = 10f;
    [SerializeField] private float smoothSpeed = 5f;

    [Header("People Settings")]
    [SerializeField] private string peopleTag = "Person";
    [SerializeField] private float maxPeopleForFullEffect = 10f;

    [Header("Color Settings")]
    [SerializeField] private Color restColor = Color.red;                   // 🔴 resting
    [SerializeField] private Color activeColor = new Color(0.5f, 0f, 0.8f); // 🟣 moving
    [SerializeField] private float movementThreshold = 0.05f;               // sensitivity

    private List<Transform> triangles = new List<Transform>();
    private List<Vector3> basePositions = new List<Vector3>();
    private List<Quaternion> baseRotations = new List<Quaternion>();
    private List<Renderer> renderers = new List<Renderer>();

    [System.Serializable]
    public class SensorData
    {
        public string sensor_id;
        public float sound_db;
        public float distance_cm;
        public string sound_state;
        public string timestamp;
    }

    private float currentSound = 0f;

    void Start()
    {
        foreach (Transform child in transform)
        {
            triangles.Add(child);
            basePositions.Add(child.localPosition);
            baseRotations.Add(child.localRotation);

            Renderer rend = child.GetComponent<Renderer>();
            renderers.Add(rend);
        }

        StartCoroutine(PollSensorData());
    }

    IEnumerator PollSensorData()
    {
        while (true)
        {
            yield return StartCoroutine(GetSensorData());
            yield return new WaitForSeconds(1f);
        }
    }

    IEnumerator GetSensorData()
    {
        using UnityWebRequest request = UnityWebRequest.Get(dataUrl);
        request.SetRequestHeader("Accept", "application/json");

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Request failed: " + request.error);
            yield break;
        }

        SensorData data = JsonUtility.FromJson<SensorData>(request.downloadHandler.text);

        if (data == null) yield break;

        if (data.sensor_id == "sona1")
        {
            float sound = data.sound_db;
            int peopleCount = GameObject.FindGameObjectsWithTag(peopleTag).Length;

            float peopleFactor = Mathf.InverseLerp(0f, maxPeopleForFullEffect, peopleCount);
            currentSound = sound * (0.3f + peopleFactor);
        }

        AnimateTriangles(currentSound);
    }

    void AnimateTriangles(float sound)
    {
        float normalized = Mathf.InverseLerp(0f, 100f, sound);

        for (int i = 0; i < triangles.Count; i++)
        {
            Transform tri = triangles[i];

            Vector3 basePos = basePositions[i];
            Quaternion baseRot = baseRotations[i];

            float seed = i * 0.25f;
            float wave = Mathf.Sin(Time.time * 1.5f + seed);

            float lift = wave * normalized * maxLift;
            lift = Mathf.Clamp(lift, -maxLift * 0.3f, maxLift * 0.5f);

            Vector3 targetPos = basePos + new Vector3(0, lift, 0);

            float angle = wave * normalized * maxRotation * 0.2f;
            Quaternion targetRot = baseRot * Quaternion.Euler(angle, 0f, 0f);

            tri.localPosition = Vector3.Lerp(
                tri.localPosition,
                targetPos,
                Time.deltaTime * smoothSpeed
            );

            tri.localRotation = Quaternion.Lerp(
                tri.localRotation,
                targetRot,
                Time.deltaTime * smoothSpeed
            );

            // 🎨 HARD COLOR SWITCH (no gradient)
            Renderer rend = renderers[i];
            if (rend != null)
            {
                float displacement = Mathf.Abs(lift) / maxLift;

                Color targetColor = displacement > movementThreshold
                    ? activeColor   // moving → purple
                    : restColor;    // resting → red

                if (rend.material.HasProperty("_BaseColor"))
                    rend.material.SetColor("_BaseColor", targetColor);
                else
                    rend.material.color = targetColor;
            }
        }
    }
}