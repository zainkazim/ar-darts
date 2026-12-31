using System;
using ARDarts;

/// <summary>Checks the scoring without Unity. See Tests/run.sh.</summary>
internal static class LayoutTest
{
    private static int failures;

    private static void Check(int expected, double radius, double degreesClockwise, string what)
    {
        double a = degreesClockwise * Math.PI / 180;
        int got = DartboardLayout.Score((float)(Math.Sin(a) * radius), (float)(Math.Cos(a) * radius));
        if (got == expected) return;
        failures++;
        Console.WriteLine("FAIL " + what + ": expected " + expected + ", got " + got);
    }

    private static int Main()
    {
        int[] clockwise = { 20, 1, 18, 4, 13, 6, 10, 15, 2, 17, 3, 19, 7, 16, 8, 11, 14, 9, 12, 5 };
        for (int i = 0; i < 20; i++)
        {
            foreach (double edge in new[] { -8.9, 0, 8.9 })
            {
                double angle = i * 18 + edge;
                string name = clockwise[i] + " at " + angle;
                Check(clockwise[i], 0.06, angle, "inner single " + name);
                Check(clockwise[i] * 3, 0.103, angle, "triple " + name);
                Check(clockwise[i], 0.13, angle, "outer single " + name);
                Check(clockwise[i] * 2, 0.166, angle, "double " + name);
                Check(0, 0.2, angle, "number ring " + name);
            }
        }
        Check(50, 0, 0, "bull");
        Check(25, 0.012, 200, "outer bull");
        Check(0, 1, 45, "far away");
        Console.WriteLine(failures == 0 ? "303 checks passed" : failures + " failed");
        return failures == 0 ? 0 : 1;
    }
}
