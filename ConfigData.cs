using System;

namespace QinjiImuLinux
{
    public enum CarrierType
    {
        Car,
        Boat
    }

    public class ConfigData
    {
        public double HeadOffset;
        public double GnssX;
        public double GnssY;
        public double GnssZ;
        public double PointX;
        public double PointY;
        public double PointZ;
        public string CoordX = "x";
        public string CoordY = "y";
        public string CoordZ = "z";
        /// <summary>定向基线长度：定位天线到定向天线的距离（米），0 表示两天线重叠。</summary>
        public double Baseline;

        public ConfigData Clone()
        {
            return (ConfigData)MemberwiseClone();
        }

        public bool DiffersFrom(ConfigData other, double eps = 0.0005)
        {
            if (other == null)
            {
                return true;
            }

            return Math.Abs(HeadOffset - other.HeadOffset) > eps
                || Math.Abs(GnssX - other.GnssX) > eps
                || Math.Abs(GnssY - other.GnssY) > eps
                || Math.Abs(GnssZ - other.GnssZ) > eps
                || Math.Abs(PointX - other.PointX) > eps
                || Math.Abs(PointY - other.PointY) > eps
                || Math.Abs(PointZ - other.PointZ) > eps
                || !string.Equals(CoordX, other.CoordX, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(CoordY, other.CoordY, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(CoordZ, other.CoordZ, StringComparison.OrdinalIgnoreCase)
                || Math.Abs(Baseline - other.Baseline) > eps;
        }
    }

    public class DeviceInfo
    {
        public string Model { get; set; } = "--";
        public string Serial { get; set; } = "--";
        public string Hardware { get; set; } = "--";
        public string Software { get; set; } = "--";
        public string BuildTime { get; set; } = "--";
    }

    public static class MountInfo
    {
        private static readonly string[] Words = { "前方", "右前方", "右侧", "右后方", "后方", "左后方", "左侧", "左前方" };

        public static string DirectionWord(double angle)
        {
            double a = Normalize(angle);
            int best = 0;
            double bestDistance = double.MaxValue;
            for (int i = 0; i < 8; i++)
            {
                double distance = Distance(a, i * 45.0);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = i;
                }
            }

            return Words[best];
        }

        public static bool IsFrontBack(double angle)
        {
            double a = Normalize(angle);
            return Distance(a, 0) <= 12 || Distance(a, 180) <= 12;
        }

        public static bool IsLeftRight(double angle)
        {
            double a = Normalize(angle);
            return Distance(a, 90) <= 12 || Distance(a, 270) <= 12;
        }

        public static string Describe(double angle)
        {
            string type = IsFrontBack(angle) ? "前后安装" : (IsLeftRight(angle) ? "左右安装" : "斜向安装");
            return type + " · 定向天线在" + DirectionWord(angle);
        }

        private static double Normalize(double angle)
        {
            double a = angle % 360;
            return a < 0 ? a + 360 : a;
        }

        private static double Distance(double a, double b)
        {
            double d = Math.Abs(a - b);
            return Math.Min(d, 360 - d);
        }
    }
}
