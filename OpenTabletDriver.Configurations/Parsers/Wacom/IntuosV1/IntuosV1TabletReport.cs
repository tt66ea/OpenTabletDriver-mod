using System.Numerics;
using System.Runtime.CompilerServices;
using OpenTabletDriver.Plugin.Tablet;

namespace OpenTabletDriver.Configurations.Parsers.Wacom.IntuosV1
{
    public struct IntuosV1TabletReport : ITabletReport, IProximityReport, ITiltReport
    {
        public IntuosV1TabletReport(byte[] report, ref uint _prevPressure, ref Vector2 _prevTilt, ref bool[] _prevPenButtons)
        {
            Raw = report;

            Position = new Vector2
            {
                X = (report[3] | report[2] << 8) << 1 | (0 & 1),
                Y = (report[5] | report[4] << 8) << 1 | (0 & 1)
            };
            Tilt = new Vector2
            {
                X = (((report[7] << 1) & 0x7E) | (report[8] >> 7)) - 64,
                Y = (report[8] & 0x7F) - 64
            };

            // Pressure = (uint)((report[6] << 3) | ((report[7] & 0xC0) >> 5) | (report[1] & 1));
            byte rawHigh = (report[1]);
            rawHigh &= 0x07; // 只保留低 4 位
            //rawHigh = rawHigh > 5 ? (byte)5 : rawHigh;
            // rawHigh >>= 1;
            int pressureVal = ((rawHigh << 8) | report[6]) & 0x0FFF;

            // 钳制最大值 (LP-190 物理极限通常是 2048)
            if (pressureVal > 2047) pressureVal = 2047;

             // 5. 虚拟笔尖 (Virtual Tip)
            bool tip = pressureVal > 1;
            Pressure = (uint)pressureVal;

            var penByte = report[1];
            PenButtons = new bool[]
            {
                tip,
                false
            };

            NearProximity = penByte.IsBitSet(6);
            HoverDistance = (uint)report[9];

            _prevPressure = Pressure;
            _prevTilt = Tilt;
            _prevPenButtons = PenButtons;
        }

        public byte[] Raw { set; get; }
        public Vector2 Position { set; get; }
        public Vector2 Tilt { set; get; }
        public uint Pressure { set; get; }
        public bool[] PenButtons { set; get; }
        public bool NearProximity { set; get; }
        public uint HoverDistance { set; get; }
    }
}
