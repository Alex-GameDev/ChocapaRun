using UnityEngine;
using UnityEngine.InputSystem;

public class Lanes : MonoBehaviour, InputSystem_Actions.IPlayerActions
{
    [SerializeField] Lane topLane;
    [SerializeField] Lane midLane;
    [SerializeField] Lane botLane;
    
    [SerializeField] Player player;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        player.transform.position = botLane.PlayerPosition;
    }

    // Update is called once per frame
    void Update()
    {
    }

    public void OnMove(InputAction.CallbackContext context)
    {
        Debug.Log("MOVE");
    }
}
