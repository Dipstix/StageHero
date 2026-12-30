using RebirthClient.Common.Visuals.Highway;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace StageHero.Looks;

/// <summary>
/// Something tall that stands over the far end of a highway. The game cuts off its picture of the highway there, so this is not in that
/// picture. It is on the same page, right behind it, so that the notes come out in front of it.
/// </summary>
internal sealed class FarThing
{
    private const float End = 21f; // FAR_END in FarEnd.hlsl

    private readonly GameObject _thing;
    private readonly Material _material;
    private readonly RectTransform _place;
    private readonly Highway _highway;
    private readonly RawImage _page;
    private readonly Vector3 _size;

    /// <summary>Throws if the game's page is not as we know it.</summary>
    public FarThing(string effect, Highway highway)
    {
        _highway = highway;
        _size = SizeOf(effect);
        var shown = highway.Camera.Camera.targetTexture;
        _page = Object.FindObjectsOfType<RawImage>().FirstOrDefault(image => shown != null && image.texture != null && image.texture.Pointer == shown.Pointer)
            ?? throw new InvalidOperationException("The game shows its highway in another way.");
        _material = EffectThing.MaterialOf(effect);
        _material.EnableKeyword("ON_PAGE");
        _thing = new GameObject($"Stage Hero {effect}") { layer = _page.gameObject.layer };
        try
        {
            var image = _thing.AddComponent<RawImage>();
            image.material = _material;
            image.raycastTarget = false;
            _place = _thing.GetComponent<RectTransform>();
            _place.SetParent(_page.transform.parent, false);
            _place.SetSiblingIndex(_page.transform.GetSiblingIndex()); // what comes first is behind
            _place.anchorMin = _place.anchorMax = _place.pivot = new Vector2(0.5f, 0.5f);
            _thing.SetActive(false);
        }
        catch
        {
            Destroy();
            throw;
        }
    }

    /// <summary>Which effects these are.</summary>
    public static bool Is(string effect) => effect.EndsWith("/Tower") || effect.EndsWith("/Stacks");

    public void Show(bool isShown)
    {
        if (_thing == null || _thing.activeSelf == isShown) return;
        if (isShown && !Place()) return;
        _thing.SetActive(isShown);
    }

    public void Destroy()
    {
        foreach (var made in new Object[] { _thing, _material }) if (made != null) Object.Destroy(made);
    }

    /// <summary>How far it goes to each side, how high, and how far below the lane, in the measure of the highway. The effects have the same numbers.</summary>
    private static Vector3 SizeOf(string effect) => effect.EndsWith("/Tower") ? new Vector3(3.8f, 8.4f, 0f) : new Vector3(3.8f, 5.8f, 0.7f);

    /// <summary>Puts it where the end of the lane is on the page.</summary>
    private bool Place()
    {
        if (_highway == null || _page == null || _highway.Camera.Camera is not { } camera || camera == null || camera.targetTexture is not { } picture || picture == null) return false;
        var room = _page.rectTransform.rect;
        Vector2 OnPage(float right, float up)
        {
            var at = camera.WorldToScreenPoint(_highway.transform.TransformPoint(new Vector3(right, up, End)));
            return new Vector2(room.x + room.width * at.x / picture.width, room.y + room.height * at.y / picture.height);
        }

        var (left, right, top) = (OnPage(-_size.x, -_size.z), OnPage(_size.x, -_size.z), OnPage(0f, _size.y));
        _place.sizeDelta = new Vector2(right.x - left.x, top.y - left.y);
        var middle = _page.transform.localPosition;
        _place.localPosition = new Vector3(middle.x + (left.x + right.x) / 2, middle.y + (left.y + top.y) / 2, middle.z);
        return true;
    }
}
