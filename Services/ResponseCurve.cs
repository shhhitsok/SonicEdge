using SonicEdge.Models;

namespace SonicEdge.Services;

/// <summary>
/// Computes the approximate frequency response of the current settings, for the
/// on-screen curve. Peaking filters are drawn as bells in log-frequency space and
/// shelves as smooth steps — accurate enough to visualize the tone shaping.
/// </summary>
public static class ResponseCurve
{
    public const double MinHz = 20;
    public const double MaxHz = 20000;

    public static IReadOnlyList<(double Hz, double Db)> Compute(EqState s, int points = 200)
    {
        var result = new List<(double, double)>(points);
        double logMin = Math.Log10(MinHz), logMax = Math.Log10(MaxHz);
        double t = Math.Clamp(s.TamerIntensity / 100.0, 0, 1);

        for (int i = 0; i < points; i++)
        {
            double f = Math.Pow(10, logMin + (logMax - logMin) * i / (points - 1));
            double db = 0;

            if (s.MasterEnabled)
            {
                foreach (var b in s.Bands)
                    db += Peaking(f, b.Frequency, b.Gain, b.Q);

                if (s.FootstepBoost)
                {
                    db += Peaking(f, 650, 4, 1.0);
                    db += Peaking(f, 1100, 3, 1.2);
                }

                if (s.TamerEnabled && t > 0.001)
                {
                    db += Peaking(f, 3800, -9 * t, 1.1);
                    db += HighShelf(f, 6500, -7 * t);
                }
            }

            result.Add((f, db));
        }

        return result;
    }

    private static double Peaking(double f, double fc, double gain, double q)
    {
        if (Math.Abs(gain) < 0.001) return 0;
        double bw = (2.0 / Math.Log(2)) * Asinh(1.0 / (2.0 * q));
        double sigma = bw / 2.3548;
        double x = Math.Log2(f / fc);
        return gain * Math.Exp(-(x * x) / (2 * sigma * sigma));
    }

    private static double HighShelf(double f, double fc, double gain, double slope = 1.1)
    {
        double x = Math.Log2(f / fc);
        return gain * 0.5 * (1 + Math.Tanh(x * slope));
    }

    private static double Asinh(double x) => Math.Log(x + Math.Sqrt(x * x + 1));
}
