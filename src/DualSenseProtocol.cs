using System;
using System.Collections.Generic;
using System.Text;

namespace DualSenseHub
{
    public sealed class DualSenseTriggerState
    {
        // 0 = Off, 1 = Continuous Resistance, 2 = Section (Weapon), 6 = Vibration
        public byte Mode { get; set; }
        public byte Param1 { get; set; }
        public byte Param2 { get; set; }
        public byte Param3 { get; set; }

        public DualSenseTriggerState()
        {
            Mode = 0;
            Param1 = 0;
            Param2 = 0;
            Param3 = 0;
        }
    }

    public sealed class DualSenseOutputState
    {
        public byte LightbarR { get; set; }
        public byte LightbarG { get; set; }
        public byte LightbarB { get; set; }
        public byte PlayerLedsMask { get; set; }
        public byte PlayerLedBrightness { get; set; } // 0 = High, 1 = Medium, 2 = Low
        public byte MuteLedMode { get; set; } // 0 = Off, 1 = Solid, 2 = Pulse
        public byte MotorRight { get; set; }
        public byte MotorLeft { get; set; }
        public bool ForceLightbarSetup { get; set; }
        public DualSenseTriggerState RightTrigger { get; set; }
        public DualSenseTriggerState LeftTrigger { get; set; }

        public DualSenseOutputState()
        {
            LightbarR = 0;
            LightbarG = 100;
            LightbarB = 255;
            PlayerLedsMask = 0x04;
            PlayerLedBrightness = 0;
            MuteLedMode = 0;
            MotorRight = 0;
            MotorLeft = 0;
            ForceLightbarSetup = true;
            RightTrigger = new DualSenseTriggerState();
            LeftTrigger = new DualSenseTriggerState();
        }
    }

    public sealed class DualSenseTelemetry
    {
        public DateTime TimestampUtc { get; set; }
        public byte ReportId { get; set; }
        public byte LeftX { get; set; }
        public byte LeftY { get; set; }
        public byte RightX { get; set; }
        public byte RightY { get; set; }
        public byte L2 { get; set; }
        public byte R2 { get; set; }
        public uint ButtonsRaw { get; set; }
        public short GyroX { get; set; }
        public short GyroY { get; set; }
        public short GyroZ { get; set; }
        public short AccelX { get; set; }
        public short AccelY { get; set; }
        public short AccelZ { get; set; }
        public bool Touch0Active { get; set; }
        public int Touch0X { get; set; }
        public int Touch0Y { get; set; }
        public bool Touch1Active { get; set; }
        public int Touch1X { get; set; }
        public int Touch1Y { get; set; }
        public int BatteryPercent { get; set; } // -1 si no disponible aun
        public int ChargingState { get; set; }  // 0=Descargando, 1=Cargando, 2=Completa, -1=Desconocido
        public bool HeadphonesConnected { get; set; }
        public bool MicConnected { get; set; }

        public DualSenseTelemetry()
        {
            TimestampUtc = DateTime.MinValue;
            LeftX = 128;
            LeftY = 128;
            RightX = 128;
            RightY = 128;
            BatteryPercent = -1;
            ChargingState = -1;
        }

        public string GetActiveButtonsSummary()
        {
            if (TimestampUtc == DateTime.MinValue) return "-";
            List<string> list = new List<string>();
            uint b0 = ButtonsRaw & 0xFF;
            uint b1 = (ButtonsRaw >> 8) & 0xFF;
            uint b2 = (ButtonsRaw >> 16) & 0xFF;

            uint dpad = b0 & 0x0F;
            if (dpad == 0) list.Add("Up");
            else if (dpad == 1) list.Add("Up+Right");
            else if (dpad == 2) list.Add("Right");
            else if (dpad == 3) list.Add("Down+Right");
            else if (dpad == 4) list.Add("Down");
            else if (dpad == 5) list.Add("Down+Left");
            else if (dpad == 6) list.Add("Left");
            else if (dpad == 7) list.Add("Up+Left");

            if ((b0 & 0x10) != 0) list.Add("Cuadrado");
            if ((b0 & 0x20) != 0) list.Add("Cruz");
            if ((b0 & 0x40) != 0) list.Add("Circulo");
            if ((b0 & 0x80) != 0) list.Add("Triangulo");

            if ((b1 & 0x01) != 0) list.Add("L1");
            if ((b1 & 0x02) != 0) list.Add("R1");
            if ((b1 & 0x04) != 0) list.Add("L2");
            if ((b1 & 0x08) != 0) list.Add("R2");
            if ((b1 & 0x10) != 0) list.Add("Create");
            if ((b1 & 0x20) != 0) list.Add("Options");
            if ((b1 & 0x40) != 0) list.Add("L3");
            if ((b1 & 0x80) != 0) list.Add("R3");

            if ((b2 & 0x01) != 0) list.Add("PS");
            if ((b2 & 0x02) != 0) list.Add("Touchpad");
            if ((b2 & 0x04) != 0) list.Add("Mute");

            if (list.Count == 0) return "Ninguno";
            return string.Join(", ", list.ToArray());
        }
    }

    public static class DualSenseProtocol
    {
        private static readonly uint[] Crc32Table = BuildCrc32Table();

        private static uint[] BuildCrc32Table()
        {
            uint[] table = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int k = 0; k < 8; k++)
                {
                    if ((c & 1) != 0)
                    {
                        c = 0xEDB88320u ^ (c >> 1);
                    }
                    else
                    {
                        c = c >> 1;
                    }
                }
                table[i] = c;
            }
            return table;
        }

        public static uint ComputeBtCrc32(byte seed, byte[] data, int length)
        {
            uint crc = 0xFFFFFFFFu;
            crc = Crc32Table[(crc ^ seed) & 0xFF] ^ (crc >> 8);
            for (int i = 0; i < length; i++)
            {
                crc = Crc32Table[(crc ^ data[i]) & 0xFF] ^ (crc >> 8);
            }
            return crc ^ 0xFFFFFFFFu;
        }

        private static void WriteTriggerBlock(byte[] common, int offset, DualSenseTriggerState trig)
        {
            if (trig == null || trig.Mode == 0)
            {
                common[offset] = 0x00; // Off
                return;
            }

            if (trig.Mode == 1)
            {
                // Continuous Resistance: Param1=start, Param2=force
                common[offset] = 0x01;
                common[offset + 1] = trig.Param1;
                common[offset + 2] = trig.Param2;
            }
            else if (trig.Mode == 2)
            {
                // Section / Weapon: Param1=start, Param2=end, Param3=force
                byte start = trig.Param1;
                byte end = trig.Param2;
                if (end <= start)
                {
                    end = (byte)Math.Min(255, start + 16);
                }
                common[offset] = 0x02;
                common[offset + 1] = start;
                common[offset + 2] = end;
                common[offset + 3] = trig.Param3;
            }
            else if (trig.Mode == 6)
            {
                // Vibration: Param1=start, Param2=amplitude, Param3=frequency
                common[offset] = 0x06;
                common[offset + 1] = trig.Param3 > 0 ? trig.Param3 : (byte)20; // frequency
                common[offset + 2] = trig.Param2; // amplitude
                common[offset + 3] = trig.Param1; // start position
            }
            else
            {
                common[offset] = trig.Mode;
                common[offset + 1] = trig.Param1;
                common[offset + 2] = trig.Param2;
                common[offset + 3] = trig.Param3;
            }
        }

        public static byte[] BuildCommonOutput(DualSenseOutputState state)
        {
            byte[] common = new byte[47];

            // valid_flag0: bit0=rumble compat, bit1=rumble enable, bit2=R2 trigger, bit3=L2 trigger
            common[0] = 0x01 | 0x02 | 0x04 | 0x08;
            // valid_flag1: bit0=mute led, bit2=lightbar RGB, bit4=player leds
            common[1] = 0x01 | 0x04 | 0x10;

            common[2] = state.MotorRight;
            common[3] = state.MotorLeft;

            common[8] = state.MuteLedMode;

            WriteTriggerBlock(common, 10, state.RightTrigger);
            WriteTriggerBlock(common, 21, state.LeftTrigger);

            // valid_flag2: bit0=LED_BRIGHTNESS_CONTROL_ENABLE (lightbar_setup se envia separado una vez al conectar)
            common[38] = 0x01;
            common[41] = 0x00;
            common[42] = state.PlayerLedBrightness;
            common[43] = (byte)(state.PlayerLedsMask & 0x1F); // 5 LEDs de jugador sin bit 0x20 extra
            common[44] = state.LightbarR;
            common[45] = state.LightbarG;
            common[46] = state.LightbarB;

            return common;
        }

        public static void ApplyLedCalibration(byte r, byte g, byte b, out byte outR, out byte outG, out byte outB)
        {
            double rn = r / 255.0;
            double gn = g / 255.0;
            double bn = b / 255.0;

            double rl = Math.Pow(rn, 1.35);
            double gl = Math.Pow(gn, 2.0) * (1.0 - 0.35 * rl);
            double bl = Math.Pow(bn, 2.2) * (1.0 - 0.72 * Math.Min(1.0, rn * 1.4));

            outR = (byte)Math.Round(Math.Max(0.0, Math.Min(1.0, rl)) * 255.0);
            outG = (byte)Math.Round(Math.Max(0.0, Math.Min(1.0, gl)) * 255.0);
            outB = (byte)Math.Round(Math.Max(0.0, Math.Min(1.0, bl)) * 255.0);
        }

        public static byte[] BuildLightbarSetupOffPacket(bool isBluetooth, int outputReportLen, ref int sequence)
        {
            byte[] common = new byte[47];
            // DS_OUTPUT_VALID_FLAG2_LIGHTBAR_SETUP_CONTROL_ENABLE (0x02) + DS_OUTPUT_LIGHTBAR_SETUP_LIGHT_OUT (0x02)
            common[38] = 0x02;
            common[41] = 0x02;
            return WrapCommonOutputPacket(isBluetooth, outputReportLen, ref sequence, common);
        }

        private static byte[] WrapCommonOutputPacket(bool isBluetooth, int outputReportLen, ref int sequence, byte[] common)
        {
            if (isBluetooth)
            {
                int len = Math.Max(78, outputReportLen);
                byte[] pkt = new byte[len];
                pkt[0] = 0x31;
                pkt[1] = (byte)((sequence & 0x0F) << 4);
                sequence = (sequence + 1) & 0x0F;
                pkt[2] = 0x10; // DS_OUTPUT_TAG
                Array.Copy(common, 0, pkt, 3, 47);

                uint crc = ComputeBtCrc32(0xA2, pkt, 74);
                pkt[74] = (byte)(crc & 0xFF);
                pkt[75] = (byte)((crc >> 8) & 0xFF);
                pkt[76] = (byte)((crc >> 16) & 0xFF);
                pkt[77] = (byte)((crc >> 24) & 0xFF);
                return pkt;
            }
            else
            {
                int len = Math.Max(48, outputReportLen);
                byte[] pkt = new byte[len];
                pkt[0] = 0x02;
                Array.Copy(common, 0, pkt, 1, 47);
                return pkt;
            }
        }

        public static byte[] BuildOutputPacket(bool isBluetooth, int outputReportLen, ref int sequence, DualSenseOutputState state)
        {
            byte[] common = BuildCommonOutput(state);
            return WrapCommonOutputPacket(isBluetooth, outputReportLen, ref sequence, common);
        }

        public static bool TryParseInputReport(byte[] buf, int length, bool isBluetooth, out DualSenseTelemetry telemetry)
        {
            telemetry = new DualSenseTelemetry();
            if (buf == null || length < 10) return false;

            byte reportId = buf[0];
            telemetry.ReportId = reportId;
            telemetry.TimestampUtc = DateTime.UtcNow;

            if (isBluetooth && reportId == 0x01)
            {
                // Modo Bluetooth basico (antes de activar Report 0x31)
                telemetry.LeftX = buf[1];
                telemetry.LeftY = buf[2];
                telemetry.RightX = buf[3];
                telemetry.RightY = buf[4];
                telemetry.ButtonsRaw = (uint)(buf[5] | (buf[6] << 8) | (buf[7] << 16));
                telemetry.L2 = buf[8];
                telemetry.R2 = buf[9];
                telemetry.BatteryPercent = -1;
                telemetry.ChargingState = -1;
                return true;
            }

            int offset = -1;
            if (isBluetooth && reportId == 0x31 && length >= 56)
            {
                offset = 2;
            }
            else if (!isBluetooth && reportId == 0x01 && length >= 55)
            {
                offset = 1;
            }

            if (offset < 0) return false;

            telemetry.LeftX = buf[offset + 0];
            telemetry.LeftY = buf[offset + 1];
            telemetry.RightX = buf[offset + 2];
            telemetry.RightY = buf[offset + 3];
            telemetry.L2 = buf[offset + 4];
            telemetry.R2 = buf[offset + 5];

            telemetry.ButtonsRaw = (uint)(buf[offset + 7] | (buf[offset + 8] << 8) | (buf[offset + 9] << 16) | (buf[offset + 10] << 24));

            telemetry.GyroX = BitConverter.ToInt16(buf, offset + 15);
            telemetry.GyroY = BitConverter.ToInt16(buf, offset + 17);
            telemetry.GyroZ = BitConverter.ToInt16(buf, offset + 19);
            telemetry.AccelX = BitConverter.ToInt16(buf, offset + 21);
            telemetry.AccelY = BitConverter.ToInt16(buf, offset + 23);
            telemetry.AccelZ = BitConverter.ToInt16(buf, offset + 25);

            byte t0b0 = buf[offset + 32];
            byte t0b1 = buf[offset + 33];
            byte t0b2 = buf[offset + 34];
            byte t0b3 = buf[offset + 35];
            telemetry.Touch0Active = (t0b0 & 0x80) == 0;
            telemetry.Touch0X = ((t0b2 & 0x0F) << 8) | t0b1;
            telemetry.Touch0Y = (t0b3 << 4) | ((t0b2 & 0xF0) >> 4);

            byte t1b0 = buf[offset + 36];
            byte t1b1 = buf[offset + 37];
            byte t1b2 = buf[offset + 38];
            byte t1b3 = buf[offset + 39];
            telemetry.Touch1Active = (t1b0 & 0x80) == 0;
            telemetry.Touch1X = ((t1b2 & 0x0F) << 8) | t1b1;
            telemetry.Touch1Y = (t1b3 << 4) | ((t1b2 & 0xF0) >> 4);

            byte batRaw = buf[offset + 52];
            int level = batRaw & 0x0F;
            int charging = (batRaw >> 4) & 0x0F;
            telemetry.ChargingState = charging;
            if (charging == 2)
            {
                telemetry.BatteryPercent = 100;
            }
            else
            {
                telemetry.BatteryPercent = Math.Min(level * 10 + 5, 100);
            }

            byte status1 = buf[offset + 53];
            telemetry.HeadphonesConnected = (status1 & 0x01) != 0;
            telemetry.MicConnected = (status1 & 0x02) != 0;
            return true;
        }
    }
}
