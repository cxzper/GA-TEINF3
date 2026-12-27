using UnityEngine;

public class Collector : MonoBehaviour
{
    public CoinManager cm;
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.CompareTag("Collectible"))
        {
            Destroy(other.gameObject);
            cm.coinCount += 1;
        }
    }
}
