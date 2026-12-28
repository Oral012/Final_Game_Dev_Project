using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// NEW SCRIPT: the animation for Krama Fury (Tvear 12).
//   - The background goes dark and "KRAMA FURY" pops up.
//   - A krama swirl turns Kun into Hanuman, who charges from Kun's place to the far end of the screen.
//     GameSession reads FistX and defeats each enemy as he reaches it.
//   - HitTime: his last punch lands at the end of the screen with a gold flash and an explosion.
//   - He runs back to Kun's place, and the swirl turns him back into Kun.
// GameSession adds this component automatically and calls Play().
// The pictures are in Assets/Sprites/Player/HanumanUltimate, and the animations are in Assets/Animation/Player:
//   Kun_HanumanUltimate (swirl, charge, punch, explosion), Kun_HanumanRunBack and Kun_HanumanTurnBack.
// They are states in Kun's Player_Controller. If you change their speed, change the times below to match.
public class KramaFuryEffect : MonoBehaviour
{
    // Seconds from ENTER until the last punch lands (Kun_HanumanUltimate_Sheet_15).
    public const float HitTime = 1.3f;

    // How far Hanuman's fist has reached. Minus infinity until he starts to charge.
    public float FistX { get; private set; } = float.NegativeInfinity;

    private const float hideKunTime = 0.27f;      // the swirl covers Kun (Sheet_3)
    private const float chargeTime = 0.5f;        // Hanuman starts to charge (Sheet_5)
    private const float explosionTime = 1.42f;    // the explosion starts (Sheet_17)
    private const float ultimateSeconds = 1.9f;   // length of the Kun_HanumanUltimate animation
    private const float runBackSeconds = 0.5f;
    private const float turnBackSeconds = 0.3f;

    private const float pixelsPerUnit = 42f;                    // same as Pixels Per Unit on the sprite sheet
    private const float feetBelowCenter = 79f / pixelsPerUnit;  // from the middle of a frame down to his feet
    private const float fistDistance = 1.2f;                    // from the middle of a frame to his fist
    private const float endOfScreenGap = 1.5f;                  // the last punch lands this far inside the screen edge

    [SerializeField, Range(0f, 1f)] private float darkness = 0.65f;
    [SerializeField, Range(0f, 1f)] private float flashStrength = 0.55f;
    [SerializeField, Min(1f)] private float explosionSize = 2.3f;

    public void Play()
    {
        FistX = float.NegativeInfinity;
        GameUI ui = GameUI.Instance;
        if (ui != null && ui.player != null && Camera.main != null)
        {
            StartCoroutine(Animate(ui, ui.player.GetComponentInChildren<SpriteRenderer>()));
        }
    }

    private IEnumerator Animate(GameUI ui, SpriteRenderer kun)
    {
        // First child of the HUD = drawn over the characters but under the words, HP and score.
        RectTransform layer = UIKit.Node("KramaFury", ui.hud.transform, UIKit.Center, Vector2.zero, Vector2.zero);
        UIKit.Stretch(layer);
        layer.SetAsFirstSibling();
        Image flash = UIKit.Img("Flash", layer, UIKit.Center, Vector2.zero, Vector2.zero, Color.clear);
        UIKit.Stretch(flash.rectTransform);
        CanvasGroup title = MakeTitle(ui, layer);

        SpriteRenderer dark = MakeDarkBackground(kun);
        SpriteRenderer hanuman = MakeSprite("Hanuman", kun);
        SpriteRenderer explosion = MakeSprite("HanumanExplosion", kun);
        explosion.enabled = false;
        Animator hanumanAnimator = hanuman.GetComponent<Animator>();
        hanumanAnimator.Play("Kun_HanumanUltimate", 0, 0f);

        Camera camera = Camera.main;
        float endX = camera.transform.position.x + camera.orthographicSize * camera.aspect - endOfScreenGap;
        Vector3 start = new Vector3(kun.transform.position.x, kun.bounds.min.y + feetBelowCenter, 0f);
        Vector3 lastPunch = new Vector3(endX, start.y, 0f);
        Vector3 end = lastPunch - new Vector3(fistDistance, 0f, 0f);
        explosion.transform.position = lastPunch;

        float runBackTime = explosionTime + 0.2f;   // he runs out of the explosion
        float backTime = runBackTime + runBackSeconds;
        bool exploded = false;
        bool runningBack = false;

        for (float time = 0f; time < backTime; time += Time.deltaTime)
        {
            kun.enabled = time < hideKunTime;

            if (time < explosionTime)
            {
                float charge = Mathf.Pow(Mathf.InverseLerp(chargeTime, HitTime, time), 1.5f);   // speeds up
                hanuman.transform.position = Vector3.Lerp(start, end, charge);
                if (time >= chargeTime)
                {
                    FistX = hanuman.transform.position.x + fistDistance;
                }
            }
            else
            {
                // The explosion stays at the end of the screen while Hanuman runs back, so it is a second picture
                // that plays the rest of the same animation.
                if (!exploded)
                {
                    exploded = true;
                    hanuman.enabled = false;
                    explosion.GetComponent<Animator>().Play("Kun_HanumanUltimate", 0, time / ultimateSeconds);
                }
                explosion.enabled = time < ultimateSeconds;
                float grow = Mathf.InverseLerp(explosionTime, explosionTime + 0.2f, time);
                explosion.transform.localScale = Vector3.one * Mathf.Lerp(1.2f, explosionSize, grow);

                if (!runningBack && time >= runBackTime)
                {
                    runningBack = true;
                    hanuman.enabled = true;
                    hanuman.flipX = true;
                    hanumanAnimator.Play("Kun_HanumanRunBack", 0, 0f);
                }
                float back = Mathf.InverseLerp(runBackTime, backTime, time);
                Vector3 home = new Vector3(kun.transform.position.x, start.y, 0f);
                hanuman.transform.position = Vector3.Lerp(end, home, back);
            }

            float fadeOut = 1f - Mathf.InverseLerp(runBackTime, runBackTime + 0.3f, time);
            dark.color = WithAlpha(GameUI.Hex("#140F2A"), darkness * Mathf.Min(Mathf.InverseLerp(0f, 0.12f, time), fadeOut));

            // Title: starts big, snaps to its normal size.
            title.transform.localScale = Vector3.one * Mathf.Lerp(1.8f, 1f, Mathf.InverseLerp(0f, 0.15f, time));
            title.alpha = Mathf.Min(Mathf.InverseLerp(0f, 0.1f, time), fadeOut);

            float flashFade = Mathf.InverseLerp(HitTime + 0.25f, HitTime, time);
            flash.color = WithAlpha(GameUI.Gold, time >= HitTime ? flashStrength * flashFade : 0f);
            yield return null;
        }

        Destroy(dark.gameObject);
        Destroy(explosion.gameObject);
        Destroy(layer.gameObject);

        // Turn back: Kun is there again, and the swirl shrinks away in front of him.
        kun.enabled = true;
        hanuman.flipX = false;
        hanumanAnimator.Play("Kun_HanumanTurnBack", 0, 0f);
        for (float time = 0f; time < turnBackSeconds; time += Time.deltaTime)
        {
            hanuman.transform.position = new Vector3(kun.transform.position.x, start.y, 0f);
            yield return null;
        }
        Destroy(hanuman.gameObject);
    }

    // A picture in front of Kun and the enemies, with Kun's animations.
    private static SpriteRenderer MakeSprite(string name, SpriteRenderer kun)
    {
        SpriteRenderer sprite = new GameObject(name).AddComponent<SpriteRenderer>();
        sprite.sharedMaterial = kun.sharedMaterial;
        sprite.sortingLayerID = kun.sortingLayerID;
        sprite.sortingOrder = kun.sortingOrder + 10;
        sprite.gameObject.AddComponent<Animator>().runtimeAnimatorController =
            kun.GetComponent<Animator>().runtimeAnimatorController;
        return sprite;
    }

    // A dark sheet between the temple background and the characters, as big as the camera view.
    private static SpriteRenderer MakeDarkBackground(SpriteRenderer kun)
    {
        Camera camera = Camera.main;
        SpriteRenderer dark = new GameObject("KramaFuryDark").AddComponent<SpriteRenderer>();
        dark.sprite = UIKit.White;
        dark.color = Color.clear;
        dark.sharedMaterial = kun.sharedMaterial;
        dark.sortingLayerName = "background";
        dark.sortingOrder = 1;

        Vector3 center = camera.transform.position;
        dark.transform.position = new Vector3(center.x, center.y, 0f);
        float height = camera.orthographicSize * 2f;
        Vector3 size = dark.sprite.bounds.size;
        dark.transform.localScale = new Vector3(height * camera.aspect / size.x, height / size.y, 1f);
        return dark;
    }

    private static CanvasGroup MakeTitle(GameUI ui, RectTransform layer)
    {
        RectTransform title = UIKit.Node("Title", layer, UIKit.Center, new Vector2(0f, 150f), new Vector2(700f, 150f));
        Label(ui, title, "KRAMA FURY", 84f, new Vector2(0f, 20f));
        UIKit.KramaStrip("Strip", title, UIKit.Center, new Vector2(0f, -36f), new Vector2(480f, 16f));
        Label(ui, title, "TVEAR 12", 30f, new Vector2(0f, -66f));
        return title.gameObject.AddComponent<CanvasGroup>();
    }

    private static void Label(GameUI ui, RectTransform parent, string text, float size, Vector2 position)
    {
        Vector2 box = new Vector2(700f, size * 1.3f);
        UIKit.Txt(ui.font, text + " shadow", parent, UIKit.Center, position + new Vector2(5f, -5f), box, text, size,
            GameUI.Hex("#6B2418"), TextAlignmentOptions.Center, true);
        UIKit.Txt(ui.font, text, parent, UIKit.Center, position, box, text, size,
            GameUI.Gold, TextAlignmentOptions.Center, true);
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }
}
