using UnityEngine;
using UnityEngine.UI;

public class GameController : MonoBehaviour
{
    int progressAmount;
    public Slider progressBar;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        progressAmount = 0;
        progressBar.value = 0;
        Gem.OnGemCollected += IncreaseProgress;
    }
    void IncreaseProgress(int amount)
    {
        progressAmount += amount;
        progressBar.value = progressAmount;

        if(progressAmount >= 100)
        {
            Debug.Log("You win!");
        }
    }
}
