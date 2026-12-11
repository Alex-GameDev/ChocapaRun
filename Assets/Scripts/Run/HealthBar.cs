using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    [SerializeField] private Player player;
    [SerializeField] private Image iconTemplate;
    [SerializeField] private Text coinCounter;

    private Image[] icons;

    private void Start()
    {
        Sprite head = player.HeadIcon;
        icons = new Image[Player.MaxHealth];
        for (int i = 0; i < icons.Length; i++)
        {
            Image icon = Instantiate(iconTemplate, transform);
            icon.sprite = head;
            icons[i] = icon;
        }

        player.HealthChanged += ShowHealth;
        player.CoinsChanged += ShowCoins;
        ShowHealth(player.CurrentHealth);
        ShowCoins(player.Coins);
    }

    private void ShowCoins(int coins)
    {
        coinCounter.text = $"Monedas  {coins}/{Player.CoinsPerLife}";
    }

    private void ShowHealth(int health)
    {
        for (int i = 0; i < icons.Length; i++)
            icons[i].gameObject.SetActive(i < health);
    }

    private void OnDestroy()
    {
        if (player == null) return;

        player.HealthChanged -= ShowHealth;
        player.CoinsChanged -= ShowCoins;
    }
}
