using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>
    /// A wall gauge that makes pressure readable: a bar with a tick for every unit of pressure, and (when attached to
    /// a sink) a highlighted band showing the safe range. The fill turns amber when too weak and red when too strong.
    /// </summary>
    public class PressureGauge : MonoBehaviour
    {
        const float FillSpeed = 5f;

        public FlowNode node;
        public FlowSink sink;
        public Sprite pixel;
        public float maxValue = 6f;
        public float width = 2.4f;
        public float height = 0.3f;

        static readonly Color BackColor = new Color(0.03f, 0.08f, 0.12f, 0.95f);
        static readonly Color BandColor = new Color(0.3f, 0.95f, 0.55f, 0.45f);
        static readonly Color FillStable = new Color(0.3f, 0.95f, 0.88f, 1f);
        static readonly Color FillUnder = new Color(1f, 0.78f, 0.3f, 1f);
        static readonly Color FillOver = new Color(1f, 0.35f, 0.25f, 1f);
        static readonly Color TickColor = new Color(0.7f, 0.85f, 0.88f, 0.55f);

        SpriteRenderer fill;
        float shown;

        void Start()
        {
            Make("Frame", width + 0.12f, height + 0.12f, 0f, new Color(0.45f, 0.58f, 0.6f, 1f), 8);
            Make("Back", width, height, 0f, BackColor, 9);

            if (sink != null)
            {
                float lo = Mathf.Clamp01(sink.minPressure / maxValue);
                float hi = Mathf.Clamp01(sink.maxPressure / maxValue);
                var band = Make("Band", (hi - lo) * width, height, -width / 2f + (lo + hi) / 2f * width, BandColor, 10);
                band.name = "SafeBand";
            }

            fill = Make("Fill", 0.01f, height * 0.6f, -width / 2f, FillStable, 11);

            for (int i = 1; i < Mathf.RoundToInt(maxValue); i++)
            {
                float x = -width / 2f + i / maxValue * width;
                Make("Tick" + i, 0.04f, height + 0.1f, x, TickColor, 12);
            }
        }

        SpriteRenderer Make(string partName, float w, float h, float x, Color color, int order)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(x, 0f, 0f);
            go.transform.localScale = new Vector3(w * GameConstants.PixelsPerUnit, h * GameConstants.PixelsPerUnit, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = pixel;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        void Update()
        {
            if (fill == null || node == null) return;

            shown = Mathf.MoveTowards(shown, node.Pressure, FillSpeed * Time.deltaTime);
            float w = Mathf.Clamp01(shown / maxValue) * width;
            float h = height * 0.6f;
            fill.transform.localScale = new Vector3(Mathf.Max(0.01f, w) * GameConstants.PixelsPerUnit, h * GameConstants.PixelsPerUnit, 1f);
            fill.transform.localPosition = new Vector3(-width / 2f + w / 2f, 0f, 0f);

            Color c = FillStable;
            if (sink != null)
            {
                if (sink.IsLatched) c = FillStable;
                else if (sink.State == SinkState.Over) c = FillOver;
                else if (sink.State == SinkState.Under) c = FillUnder;
            }
            fill.color = c;
        }
    }
}
