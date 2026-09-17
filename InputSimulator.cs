using System;
using System.Runtime.InteropServices;

namespace FrMacro
{
    public static class InputSimulator
    {
        [DllImport("user32.dll")]
        private static extern bool SetCursorPos(int x, int y);

        [DllImport("user32.dll")]
        private static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, UIntPtr dwExtraInfo);

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        private const uint MOUSEEVENTF_MOVE = 0x0001;
        private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP = 0x0004;
        private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        private const uint MOUSEEVENTF_RIGHTUP = 0x0010;
        private const uint MOUSEEVENTF_MIDDLEDOWN = 0x0020;
        private const uint MOUSEEVENTF_MIDDLEUP = 0x0040;
        private const uint MOUSEEVENTF_WHEEL = 0x0800;

        private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
        private const uint KEYEVENTF_KEYUP = 0x0002;

        public static void SimulateEvent(MacroEvent evt)
        {
            if (evt == null) return;

            switch (evt.Type)
            {
                case MacroEventType.MouseMove:
                    SetCursorPos(evt.X, evt.Y);
                    break;

                case MacroEventType.MouseDown:
                    SetCursorPos(evt.X, evt.Y);
                    uint downFlag = 0;
                    if (evt.Button == MouseButtonType.Left) downFlag = MOUSEEVENTF_LEFTDOWN;
                    else if (evt.Button == MouseButtonType.Right) downFlag = MOUSEEVENTF_RIGHTDOWN;
                    else if (evt.Button == MouseButtonType.Middle) downFlag = MOUSEEVENTF_MIDDLEDOWN;

                    if (downFlag != 0)
                    {
                        mouse_event(downFlag, 0, 0, 0, UIntPtr.Zero);
                    }
                    break;

                case MacroEventType.MouseUp:
                    SetCursorPos(evt.X, evt.Y);
                    uint upFlag = 0;
                    if (evt.Button == MouseButtonType.Left) upFlag = MOUSEEVENTF_LEFTUP;
                    else if (evt.Button == MouseButtonType.Right) upFlag = MOUSEEVENTF_RIGHTUP;
                    else if (evt.Button == MouseButtonType.Middle) upFlag = MOUSEEVENTF_MIDDLEUP;

                    if (upFlag != 0)
                    {
                        mouse_event(upFlag, 0, 0, 0, UIntPtr.Zero);
                    }
                    break;

                case MacroEventType.MouseWheel:
                    mouse_event(MOUSEEVENTF_WHEEL, 0, 0, (uint)evt.WheelDelta, UIntPtr.Zero);
                    break;

                case MacroEventType.KeyDown:
                    uint kdFlags = 0;
                    if (evt.ExtendedKey) kdFlags |= KEYEVENTF_EXTENDEDKEY;
                    keybd_event((byte)evt.KeyCode, (byte)evt.ScanCode, kdFlags, UIntPtr.Zero);
                    break;

                case MacroEventType.KeyUp:
                    uint kuFlags = KEYEVENTF_KEYUP;
                    if (evt.ExtendedKey) kuFlags |= KEYEVENTF_EXTENDEDKEY;
                    keybd_event((byte)evt.KeyCode, (byte)evt.ScanCode, kuFlags, UIntPtr.Zero);
                    break;
            }
        }
    }
}
