using System.Collections;
using UnityEngine;

/// <summary>Turns the imported Surah Al Yasin page sheets over the Quran at a measured book scale.</summary>
public sealed class QuranPageTurner : MonoBehaviour
{
    public event System.Action<int, bool> PageTurned;
    [SerializeField] Transform pagesRoot;
    [SerializeField] Transform[] pages;
    [SerializeField] float turnDuration = 0.72f;

    public int TurnCount => pages?.Length ?? 0;
    int nextPage;
    bool busy;
    Vector3[] restingPositions;
    Quaternion[] restingRotations;
    float pageSpacing;

    public void Configure(Transform root, Transform[] pageTransforms, int pageCount, float width, float height)
    {
        pagesRoot = root;
        pages = pageTransforms;
        restingPositions = null;
        restingRotations = null;
        nextPage = 0;
    }

    public void ResetPages()
    {
        if (pages == null || pages.Length == 0) return;
        PreparePagePositions();
        StopAllCoroutines();
        for (int i = 0; i < pages.Length; i++)
        {
            if (!pages[i]) continue;
            pages[i].localRotation = restingRotations[i];
            pages[i].position = restingPositions[i];
        }
        nextPage = 0;
        busy = false;
    }

    public void TurnNext()
    {
        if (!busy && pages != null && nextPage < pages.Length)
        {
            PreparePagePositions();
            StartCoroutine(Turn(nextPage++, false));
        }
    }

    public void TurnPrevious()
    {
        if (!busy && pages != null && nextPage > 0)
        {
            PreparePagePositions();
            StartCoroutine(Turn(--nextPage, true));
        }
    }

    void PreparePagePositions()
    {
        if (restingPositions != null) return;
        restingPositions = new Vector3[pages.Length];
        restingRotations = new Quaternion[pages.Length];
        for (int i = 0; i < pages.Length; i++)
        {
            restingPositions[i] = pages[i].position;
            restingRotations[i] = pages[i].localRotation;
        }
        pageSpacing = pages.Length > 1
            ? Mathf.Abs(restingPositions[0].y - restingPositions[1].y)
            : .0015f;
    }

    IEnumerator Turn(int index, bool reverse)
    {
        busy = true;
        var page = pages[index];
        var start = page.localRotation;
        var end = reverse ? restingRotations[index]
            : restingRotations[index] * Quaternion.AngleAxis(180f, Vector3.up);
        var startPosition = page.position;
        var targetPosition = reverse ? restingPositions[index]
            : new Vector3(restingPositions[index].x,
                restingPositions[pages.Length - 1].y + index * pageSpacing,
                restingPositions[index].z);
        var t = 0f;
        while (t < turnDuration)
        {
            t += Time.deltaTime;
            var u = Mathf.Clamp01(t / turnDuration);
            var eased = u * u * (3f - 2f * u);
            // The imported leaf's local Y axis runs along the spine. Lift the left edge over it.
            page.localRotation = start * Quaternion.AngleAxis((reverse ? -180f : 180f) * eased, Vector3.up);
            page.position = Vector3.Lerp(startPosition, targetPosition, eased);
            yield return null;
        }
        page.localRotation = end;
        page.position = targetPosition;
        busy = false;
        PageTurned?.Invoke(index, !reverse);
    }
}
