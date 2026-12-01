using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class Lanes : MonoBehaviour
{
    [SerializeField] Lane topLane;
    [SerializeField] Lane midLane;
    [SerializeField] Lane botLane;
    
    [SerializeField] Player player;

    PlayerController actions;

    private Lane[] lanes;
    private int currentLane = 1;

    void Awake()
    {
        lanes = new Lane[] { topLane, midLane, botLane };

        actions = new PlayerController();
        //actions.Player.Move.performed += Move;

        actions.Player.Move.started += Move;

        actions.Player.Move.performed +=
            ctx => Debug.Log("JUMP PERFORMED");

        actions.Player.Move.canceled +=
            ctx => Debug.Log("JUMP CANCELED");
    }

    private void Start()
    {
        currentLane = 1;
        player.transform.position = lanes[currentLane].PlayerPosition;
    }

    private void OnDestroy()
    {
        actions.Player.Move.performed -= Move;
    }

    private void OnEnable()
    {
        actions.Player.Enable();
    }


    private void OnDisable()
    {
        actions.Player.Disable();
    }

    public Lane GetLane(int id)
    {
        return lanes[currentLane];
    }

    private void Move(InputAction.CallbackContext context)
    {
        float dir = context.ReadValue<float>();
        if (dir > 0)
        {
            if (currentLane >= lanes.Length - 1) return;
            currentLane++;
        } 
        else
        {
            if (currentLane <= 0) return;
            currentLane--;

        }

        player.transform.position = lanes[currentLane].PlayerPosition;
    }

}
