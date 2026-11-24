using TMPro;
using UnityEngine;

namespace EMS.Training
{
    // A small physical display attached to the equipment, never to the view camera.
    // Values come only from the completed immutable observation.
    public sealed class EMSInstrumentDisplay : MonoBehaviour
    {
        [SerializeField] TextMeshProUGUI text;
        public string Content => text ? text.text : string.Empty;
        void Awake(){if(!text)text=GetComponentInChildren<TextMeshProUGUI>();}

        public static EMSInstrumentDisplay Create(Transform parent, Vector3 position,
            Quaternion rotation, Vector2 dimensions)
        {
            var go = new GameObject("Instrument display", typeof(Canvas));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.transform.localScale = Vector3.one * .0001f;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = dimensions;
            var label = new GameObject("Readout", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(rect, false);
            var display = go.AddComponent<EMSInstrumentDisplay>();
            display.text = label.GetComponent<TextMeshProUGUI>();
            display.text.font = Resources.Load<TMP_FontAsset>("Fonts/Atkinson-SDF");
            display.text.rectTransform.sizeDelta = dimensions - Vector2.one * 20;
            display.text.fontSize = dimensions.x > 500 ? 65 : 37;
            display.text.enableAutoSizing = false;
            display.text.alignment = TextAlignmentOptions.Center;
            display.text.color = new Color32(188, 242, 229, 255);
            display.text.raycastTarget = false;
            display.text.richText = false;
            display.Ready();
            return display;
        }

        public void Ready() => Set("DEMO\n—\nReady");
        public void Acquiring() => Set("DEMO\n—\nAcquiring");
        public void Interrupted() => Set("DEMO\n—\nInterrupted");
        public void Complete(EMSToolReading reading)
        {
            if (reading.HasBloodPressure)
                Set($"DEMO · mmHg\n{reading.Systolic} / {reading.Diastolic}\nRecorded");
            else if (reading.HasSaturation)
                Set($"DEMO\n{reading.Saturation}%\n{reading.Pulse} bpm");
        }
        void Set(string value) { if (text && text.text != value) text.text = value; }
    }
}
