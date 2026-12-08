using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    [SerializeField] private Player player;
    [SerializeField] private Image iconTemplate;

    private Image[] icons;

    private void Start()
    {
        Sprite head = player.HeadIcon;
        icons = new Image[player.CurrentHealth];
        for (int i = 0; i < icons.Length; i++)
        {
            Image icon = Instantiate(iconTemplate, transform);
            icon.sprite = head;
            icons[i] = icon;
        }

        player.HealthChanged += ShowHealth;
        ShowHealth(player.CurrentHealth);
    }

    private void ShowHealth(int health)
    {
        for (int i = 0; i < icons.Length; i++)
            icons[i].gameObject.SetActive(i < health);
    }

    private void OnDestroy()
    {
        if (player != null) player.HealthChanged -= ShowHealth;
    }
}
