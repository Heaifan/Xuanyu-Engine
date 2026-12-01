using System.Numerics;

namespace XuanYu.Editor.Pages;

internal readonly record struct ZocContourVertex(double X, double Y, Vector4 Scores)
{
    public float Score(int label) => label switch
    {
        0 => Scores.X, 1 => Scores.Y, 2 => Scores.Z, _ => Scores.W
    };

    public int Winner
    {
        get
        {
            int best = 0;
            for (int i = 1; i < 4; i++)
                if (Score(i) > Score(best)) best = i;
            return best;
        }
    }

    public ZocContourVertex Mix(ZocContourVertex other, double t) =>
        new(X + (other.X - X) * t, Y + (other.Y - Y) * t,
            Vector4.Lerp(Scores, other.Scores, (float)t));
}