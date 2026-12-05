using UnityEngine;

public class BedInteract : MonoBehaviour
{
    [Header("Cài đặt đi ngủ")]
    public float interactRange = 2.5f;
    public KeyCode sleepKey = KeyCode.F;
    public GameObject sleepPromptUI; // (Tùy chọn) Chữ hiện lên "Nhấn [F] để đi ngủ"

    private Transform player;

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        else
        {
            PlayerFarming pf = FindFirstObjectByType<PlayerFarming>();
            if (pf != null) player = pf.transform;
        }

        if (sleepPromptUI != null)
            sleepPromptUI.SetActive(false);
    }

    void Update()
    {
        if (player == null || TimeManager.Instance == null) return;

        bool isNear = Vector3.Distance(transform.position, player.position) <= interactRange
                      && !TimeManager.Instance.IsSleeping;

        if (sleepPromptUI != null)
            sleepPromptUI.SetActive(isNear);
        if (sleepPromptUI != null)
        {
            sleepPromptUI.SetActive(isNear);

            // Luôn xoay bảng chữ hướng thẳng về phía Camera
            if (isNear && Camera.main != null)
            {
                sleepPromptUI.transform.forward = Camera.main.transform.forward;
            }
        }
        if (isNear && Input.GetKeyDown(sleepKey))
        {
            TimeManager.Instance.SleepToNextDay();
        }
    }
}