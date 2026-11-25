using UnityEngine;

public class ClothingManager : MonoBehaviour
{
    public GameObject[] hats;

    private int currentHat = 0;

    void Start()
    {
        UpdateHat();
    }

    public void NextHat()
    {
        currentHat++;

        if (currentHat >= hats.Length)
            currentHat = 0;

        UpdateHat();
    }

    public void PreviousHat()
    {
        currentHat--;

        if (currentHat < 0)
            currentHat = hats.Length - 1;

        UpdateHat();
    }

    void UpdateHat()
    {
        for (int i = 0; i < hats.Length; i++)
        {
            hats[i].SetActive(i == currentHat);
        }
    }
}

