using UnityEngine;

namespace CatchTheFruit
{
    /// <summary>
    /// Gentle slow-rotating hype overlay (hidden during calm normal gameplay;
    /// fades in subtly only when Stack >= 5 or MEGA / FEAST skill is active).
    /// </summary>
    public class SlowSpin2D : MonoBehaviour
    {
        [SerializeField] private float degreesPerSecond = 8.0f;
        [SerializeField] private float hypeAlpha = 0.11f;
        [SerializeField] private float fadeSpeed = 3.5f;

        private SpriteRenderer _sr;
        private float _currentAlpha;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (_sr != null)
            {
                Color c = _sr.color;
                c.a = 0f;
                _sr.color = c;
            }
        }

        private void Update()
        {
            bool isHype = false;
            var gm = GameManager.Instance;
            if (gm != null && gm.CurrentState == GameState.Playing)
            {
                if (gm.BasketFruitCount >= 5) isHype = true;
            }
            var em = EventManager.Instance;
            if (em != null && (em.ActiveEvent == EventType.MegaBasket || em.ActiveEvent == EventType.Feast))
            {
                isHype = true;
            }

            float targetAlpha = isHype ? hypeAlpha : 0f;
            _currentAlpha = Mathf.MoveTowards(_currentAlpha, targetAlpha, fadeSpeed * hypeAlpha * Time.unscaledDeltaTime);

            if (_sr != null)
            {
                Color c = _sr.color;
                c.a = _currentAlpha;
                _sr.color = c;
            }

            if (_currentAlpha > 0.002f)
            {
                transform.Rotate(0f, 0f, -degreesPerSecond * Time.unscaledDeltaTime);
            }
        }
    }
}
