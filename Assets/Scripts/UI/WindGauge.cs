using RocketToTheMoon.Core;
using UnityEngine;

namespace RocketToTheMoon.UI
{
    // A ruler with zero in the middle. The bar grows to the side the wind blows, longer for stronger wind.
    public class WindGauge : MonoBehaviour
    {
        [SerializeField]
        FlightSimulator simulator;

        [SerializeField]
        RectTransform bar;

        // Stretches the bar from the middle towards the wind. A full side is the strongest wind.
        void Update()
        {
            float wind = simulator.CurrentWind;
            bar.anchorMin = new Vector2(0.5f + Mathf.Min(0f, wind) * 0.5f, bar.anchorMin.y);
            bar.anchorMax = new Vector2(0.5f + Mathf.Max(0f, wind) * 0.5f, bar.anchorMax.y);
        }
    }
}
