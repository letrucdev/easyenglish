namespace EasyEnglish.App.Capture;

public static class KeyboardState
{
    // GetAsyncKeyState sets the high bit while the key is down: https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-getasynckeystate
    public const short KeyDownBit = unchecked((short)0x8000);
}