using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace FrMacro
{
    public class InputHook : IDisposable
    {
        private const int WH_MOUSE_LL = 14;
        private const int WH_KEYBOARD_LL = 13;

        private const int WM_MOUSEMOVE = 0x0200;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_LBUTTONUP = 0x0202;
        private const int WM_RBUTTONDOWN = 0x0204;
        private const int WM_RBUTTONUP = 0x0205;
        private const int WM_MBUTTONDOWN = 0x0207;
        private const int WM_MBUTTONUP = 0x0208;
        private const int WM_MOUSEWHEEL = 0x020A;

        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;

        private delegate IntPtr LowLevelProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int x;
            public int y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        private IntPtr _mouseHookId = IntPtr.Zero;
        private IntPtr _keyboardHookId = IntPtr.Zero;

        private readonly LowLevelProc _mouseProc;
        private readonly LowLevelProc _keyboardProc;

        private int _lastMoveX = -1;
        private int _lastMoveY = -1;
        private long _lastMoveTick = 0;

        public event Action<MacroEvent> OnEventCaptured;

        public bool IsHooked
        {
            get
            {
                return _mouseHookId != IntPtr.Zero || _keyboardHookId != IntPtr.Zero;
            }
        }

        public InputHook()
        {
            _mouseProc = MouseHookCallback;
            _keyboardProc = KeyboardHookCallback;
        }

        public void Start()
        {
            if (IsHooked) return;

            _lastMoveX = -1;
            _lastMoveY = -1;
            _lastMoveTick = 0;

            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                IntPtr moduleHandle = GetModuleHandle(curModule.ModuleName);
                _mouseHookId = SetWindowsHookEx(WH_MOUSE_LL, _mouseProc, moduleHandle, 0);
                _keyboardHookId = SetWindowsHookEx(WH_KEYBOARD_LL, _keyboardProc, moduleHandle, 0);
            }
        }

        public void Stop()
        {
            if (_mouseHookId != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_mouseHookId);
                _mouseHookId = IntPtr.Zero;
            }

            if (_keyboardHookId != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_keyboardHookId);
                _keyboardHookId = IntPtr.Zero;
            }
        }

        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && OnEventCaptured != null)
            {
                MSLLHOOKSTRUCT hookStruct = (MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(MSLLHOOKSTRUCT));
                int msg = wParam.ToInt32();

                MacroEvent evt = null;

                switch (msg)
                {
                    case WM_MOUSEMOVE:
                        long now = Environment.TickCount;
                        if (hookStruct.pt.x != _lastMoveX || hookStruct.pt.y != _lastMoveY)
                        {
                            // Limitar a ~100Hz para no saturar memoria ni archivo
                            if (now - _lastMoveTick >= 10)
                            {
                                _lastMoveX = hookStruct.pt.x;
                                _lastMoveY = hookStruct.pt.y;
                                _lastMoveTick = now;

                                evt = new MacroEvent
                                {
                                    Type = MacroEventType.MouseMove,
                                    X = hookStruct.pt.x,
                                    Y = hookStruct.pt.y
                                };
                            }
                        }
                        break;
                    case WM_LBUTTONDOWN:
                        _lastMoveX = hookStruct.pt.x;
                        _lastMoveY = hookStruct.pt.y;
                        evt = new MacroEvent
                        {
                            Type = MacroEventType.MouseDown,
                            Button = MouseButtonType.Left,
                            X = hookStruct.pt.x,
                            Y = hookStruct.pt.y
                        };
                        break;
                    case WM_LBUTTONUP:
                        _lastMoveX = hookStruct.pt.x;
                        _lastMoveY = hookStruct.pt.y;
                        evt = new MacroEvent
                        {
                            Type = MacroEventType.MouseUp,
                            Button = MouseButtonType.Left,
                            X = hookStruct.pt.x,
                            Y = hookStruct.pt.y
                        };
                        break;
                    case WM_RBUTTONDOWN:
                        _lastMoveX = hookStruct.pt.x;
                        _lastMoveY = hookStruct.pt.y;
                        evt = new MacroEvent
                        {
                            Type = MacroEventType.MouseDown,
                            Button = MouseButtonType.Right,
                            X = hookStruct.pt.x,
                            Y = hookStruct.pt.y
                        };
                        break;
                    case WM_RBUTTONUP:
                        _lastMoveX = hookStruct.pt.x;
                        _lastMoveY = hookStruct.pt.y;
                        evt = new MacroEvent
                        {
                            Type = MacroEventType.MouseUp,
                            Button = MouseButtonType.Right,
                            X = hookStruct.pt.x,
                            Y = hookStruct.pt.y
                        };
                        break;
                    case WM_MBUTTONDOWN:
                        _lastMoveX = hookStruct.pt.x;
                        _lastMoveY = hookStruct.pt.y;
                        evt = new MacroEvent
                        {
                            Type = MacroEventType.MouseDown,
                            Button = MouseButtonType.Middle,
                            X = hookStruct.pt.x,
                            Y = hookStruct.pt.y
                        };
                        break;
                    case WM_MBUTTONUP:
                        _lastMoveX = hookStruct.pt.x;
                        _lastMoveY = hookStruct.pt.y;
                        evt = new MacroEvent
                        {
                            Type = MacroEventType.MouseUp,
                            Button = MouseButtonType.Middle,
                            X = hookStruct.pt.x,
                            Y = hookStruct.pt.y
                        };
                        break;
                    case WM_MOUSEWHEEL:
                        short delta = (short)((hookStruct.mouseData >> 16) & 0xffff);
                        evt = new MacroEvent
                        {
                            Type = MacroEventType.MouseWheel,
                            WheelDelta = delta,
                            X = hookStruct.pt.x,
                            Y = hookStruct.pt.y
                        };
                        break;
                }

                if (evt != null)
                {
                    OnEventCaptured(evt);
                }
            }

            return CallNextHookEx(_mouseHookId, nCode, wParam, lParam);
        }

        private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && OnEventCaptured != null)
            {
                KBDLLHOOKSTRUCT hookStruct = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
                int msg = wParam.ToInt32();

                bool isDown = (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN);
                bool isUp = (msg == WM_KEYUP || msg == WM_SYSKEYUP);

                if (isDown || isUp)
                {
                    MacroEvent evt = new MacroEvent
                    {
                        Type = isDown ? MacroEventType.KeyDown : MacroEventType.KeyUp,
                        KeyCode = (int)hookStruct.vkCode,
                        ScanCode = (int)hookStruct.scanCode,
                        ExtendedKey = (hookStruct.flags & 1) != 0
                    };
                    OnEventCaptured(evt);
                }
            }

            return CallNextHookEx(_keyboardHookId, nCode, wParam, lParam);
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
