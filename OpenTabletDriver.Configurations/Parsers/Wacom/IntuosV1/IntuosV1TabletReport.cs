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
                X = (report[3] | report[2] << 8) << 1 | ((report[9] >> 1) & 1),
                Y = (report[5] | report[4] << 8) << 1 | (report[9] & 1)
            };
            Tilt = new Vector2
            {
                X = (((report[7] << 1) & 0x7E) | (report[8] >> 7)) - 64,
                Y = (report[8] & 0x7F) - 64
            };

            // Pressure = (uint)((report[6] << 3) | ((report[7] & 0xC0) >> 5) | (report[1] & 1));
            
            byte rawHigh = report[6];

            // 手术过程:
            // 1. (rawHigh & ~0x0C): 把 Bit 2 和 Bit 3 挖空，保留其他位 (如 1, 2, 16...)
            // 2. (rawHigh & 0x04) << 1: 把原来的 Bit 2 (4) 移到 Bit 3 (8)
            // 3. (rawHigh & 0x08) >> 1: 把原来的 Bit 3 (8) 移到 Bit 2 (4)
            byte fixedHigh = (byte)((rawHigh & ~0x0C) | ((rawHigh & 0x04) << 1) | ((rawHigh & 0x08) >> 1));

            // 组合低位 (data[7]) 获得最终压力
            // 掩码 0x0FFF 依然保留，以防万一最高位有干扰
            int pressureVal = ((fixedHigh << 8) | report[7]) & 0x0FFF;

            // 钳制最大值 (LP-190 物理极限通常是 2048)
            if (pressureVal > 2047) pressureVal = 2047;

             // 5. 虚拟笔尖 (Virtual Tip)
            // 阈值设为 10 (约 0.5% 压力)，既灵敏又防误触
            bool tip = pressureVal > 10;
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
