using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    [SerializeField] private Player player;
    [SerializeField] private Game game;
    [SerializeField] private Image iconTemplate;
    [SerializeField] private Text distanceCounter;

    private Image[] icons;
    private long displayedDistance = -1;

    internal static string FormatDistance(long distance) => $"Distancia  {distance} m";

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
        ShowHealth(player.CurrentHealth);
    }

    private void LateUpdate()
    {
        long distance = (long)game.DistanceTraveled;
        if (displayedDistance == distance) return;

        displayedDistance = distance;
        distanceCounter.text = FormatDistance(distance);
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
    }
}
