using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerFishing : MonoBehaviour
{
    private Animator anim;
    private float lastX = 0f;
    private float lastY = -1f;

    void Start()
    {
        anim = GetComponent<Animator>();
    }

    void Update()
    {
        if (anim == null) return;

        float x = anim.GetFloat("MoveX");
        float y = anim.GetFloat("MoveY");

        if (Mathf.Abs(x) > 0.01f || Mathf.Abs(y) > 0.01f)
        {
            lastX = x;
            lastY = y;
        }

        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            anim.SetFloat("FishX", lastX);
            anim.SetFloat("FishY", lastY);
            anim.SetTrigger("Cast");
        }
    }
}