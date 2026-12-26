using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Reads keyboard and mouse. Works with both the old and the new Unity Input System.
public static class GameInput
{
    public static Vector2 Move()
    {
        float x = 0, y = 0;
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k != null)
        {
            if (k.wKey.isPressed || k.upArrowKey.isPressed) y += 1;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) y -= 1;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1;
        }
#else
        x = Input.GetAxisRaw("Horizontal");
        y = Input.GetAxisRaw("Vertical");
#endif
        return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
    }

    public static Vector2 Look()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current == null) return Vector2.zero;
        return Mouse.current.delta.ReadValue() * 0.08f;
#else
        return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 2f;
#endif
    }

    public static bool Run()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
#else
        return Input.GetKey(KeyCode.LeftShift);
#endif
    }

    public static bool RestartPressed()     { return KeyDown('R'); }
    public static bool InteractPressed()    { return KeyDown('E'); }
    public static bool FlashlightPressed()  { return KeyDown('F'); }
    public static bool ClosePressed()       { return KeyDown('Q'); }
    public static bool ContinuePressed()    { return KeyDown(' '); }
    public static bool SubmitPressed()      { return KeyDown('\n'); }
    public static bool NumberPressed(int n) { return KeyDown((char)('0' + n)); }

    // Space, Enter or a left click: go on to the next story page
    public static bool NextPressed() { return ContinuePressed() || SubmitPressed() || ClickPressed(); }

    public static bool ClickPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }

    public static bool EscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    static bool KeyDown(char c)
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return false;
        switch (c)
        {
            case 'R': return k.rKey.wasPressedThisFrame;
            case 'E': return k.eKey.wasPressedThisFrame;
            case 'F': return k.fKey.wasPressedThisFrame;
            case 'Q': return k.qKey.wasPressedThisFrame;
            case ' ': return k.spaceKey.wasPressedThisFrame;
            case '\n': return k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame;
            case '1': return k.digit1Key.wasPressedThisFrame;
            case '2': return k.digit2Key.wasPressedThisFrame;
            case '3': return k.digit3Key.wasPressedThisFrame;
        }
        return false;
#else
        switch (c)
        {
            case 'R': return Input.GetKeyDown(KeyCode.R);
            case 'E': return Input.GetKeyDown(KeyCode.E);
            case 'F': return Input.GetKeyDown(KeyCode.F);
            case 'Q': return Input.GetKeyDown(KeyCode.Q);
            case ' ': return Input.GetKeyDown(KeyCode.Space);
            case '\n': return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            case '1': return Input.GetKeyDown(KeyCode.Alpha1);
            case '2': return Input.GetKeyDown(KeyCode.Alpha2);
            case '3': return Input.GetKeyDown(KeyCode.Alpha3);
        }
        return false;
#endif
    }
}
