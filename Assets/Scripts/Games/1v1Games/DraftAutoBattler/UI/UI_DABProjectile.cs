using UnityEngine;
using UnityEngine.UI;

namespace DraftAutoBattler
{
    /// <summary>
    /// A simple image that flies in a straight line from a source to a target and destroys itself on arrival.
    /// </summary>
    public class UI_DABProjectile : MonoBehaviour
    {
        private RectTransform Rect;
        private Vector2 From;
        private Vector2 To;
        private float Duration;
        private float Elapsed;
        private bool RotateToDirection;

        public static UI_DABProjectile Spawn(RectTransform layer, Vector2 from, Vector2 to, float duration, Sprite sprite, Color color, float size)
        {
            Image img = DABUIFactory.CreateImage("Projectile", layer, sprite != null ? Color.white : color, sprite);
            UI_DABProjectile projectile = img.gameObject.AddComponent<UI_DABProjectile>();
            projectile.Rect = img.rectTransform;
            projectile.From = from;
            projectile.To = to;
            projectile.Duration = Mathf.Max(0.01f, duration);
            projectile.RotateToDirection = sprite != null;

            projectile.Rect.anchorMin = projectile.Rect.anchorMax = new Vector2(0.5f, 0.5f);
            projectile.Rect.pivot = new Vector2(0.5f, 0.5f);
            projectile.Rect.sizeDelta = new Vector2(size, size);
            projectile.Rect.anchoredPosition = from;

            Vector2 dir = to - from;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            // Without a sprite, show a diamond. With a sprite, assume it points to the right.
            projectile.Rect.localEulerAngles = new Vector3(0, 0, projectile.RotateToDirection ? angle : 45f);
            return projectile;
        }

        private void Update()
        {
            Elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(Elapsed / Duration);
            Rect.anchoredPosition = Vector2.Lerp(From, To, t);
            if (t >= 1f) Destroy(gameObject);
        }
    }
}
