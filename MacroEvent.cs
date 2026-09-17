using System;
using System.Collections.Generic;

namespace FrMacro
{
    public enum MacroEventType
    {
        MouseMove = 1,
        MouseDown = 2,
        MouseUp = 3,
        MouseWheel = 4,
        KeyDown = 5,
        KeyUp = 6
    }

    public enum MouseButtonType
    {
        None = 0,
        Left = 1,
        Right = 2,
        Middle = 3,
        XButton1 = 4,
        XButton2 = 5
    }

    [Serializable]
    public class MacroEvent
    {
        public MacroEventType Type { get; set; }
        public long TimestampMs { get; set; } // Tiempo relativo en ms

        // Propiedades de Mouse
        public int X { get; set; }
        public int Y { get; set; }
        public MouseButtonType Button { get; set; }
        public int WheelDelta { get; set; }

        // Propiedades de Teclado
        public int KeyCode { get; set; }     // Virtual-Key code
        public int ScanCode { get; set; }    // Hardware scan code
        public bool ExtendedKey { get; set; }

        public MacroEvent()
        {
        }
    }

    [Serializable]
    public class MacroData
    {
        public string Name { get; set; }
        public string CreatedAt { get; set; }
        public long TotalDurationMs { get; set; }
        public double Speed { get; set; }
        public bool Loop { get; set; }
        public List<MacroEvent> Events { get; set; }

        public MacroData()
        {
            Events = new List<MacroEvent>();
            Speed = 1.0;
            Loop = false;
            CreatedAt = DateTime.Now.ToString("s");
        }
    }
}
