namespace Pugling.Api.Exercises;

/// <summary>
/// Draws a quadratic equation of a <see cref="QuadraticPattern"/> backwards from smooth solutions (B-5103): the solutions
/// are picked first and the coefficients follow, so the numbers a child meets stay whole or half and the pattern - not the
/// arithmetic - is what is practised. Stateless; the random source comes from the caller (a seed per pattern and day).
/// </summary>
public static class QuadraticEquationGenerator
{
    /// <summary>Tolerance of a generated equation: the solutions are whole or half, two decimals say them exactly.</summary>
    public const decimal Tolerance = 0.01m;

    /// <summary>One equation of the pattern. Every result passes <see cref="QuadraticEquationExerciseType.Validate"/>.</summary>
    public static QuadraticEquation Generate(QuadraticPattern pattern, Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        switch (pattern)
        {
            case QuadraticPattern.PureSquare:
                var r = random.Next(1, 13);
                return new(1, 0, -r * r, Tolerance);
            case QuadraticPattern.MissingAbsolute:
                // Either sign: x² - 5x = 0 and x² + 5x = 0 are different habits to break.
                var d = random.Next(2, 13) * (random.Next(2) == 0 ? 1 : -1);
                return new(1, -d, 0, Tolerance);
            case QuadraticPattern.Vieta:
                var (x1, x2) = Distinct(random, () => NonZero(random, 9));
                return new(1, -(x1 + x2), x1 * x2, Tolerance);
            case QuadraticPattern.PqFormula:
                // Halves (k/2), at least one of them odd so the equation really carries decimals in p or q.
                var (k1, k2) = Distinct(random, () => random.Next(-18, 19), (a, b) => (a + b) % 2 != 0 || a % 2 != 0);
                decimal h1 = k1 / 2m, h2 = k2 / 2m;
                return new(1, -(h1 + h2), h1 * h2, Tolerance);
            case QuadraticPattern.NoSolution:
                // (x + b)² + k with k ≥ 1: the discriminant is -4k, never 0.
                var b = random.Next(-6, 7);
                return new(1, 2 * b, b * b + random.Next(1, 10), Tolerance);
            default:
                throw new ArgumentOutOfRangeException(nameof(pattern), pattern, "Unknown pattern.");
        }
    }

    // A non-zero integer within ±max (zero as a solution is its own pattern).
    private static int NonZero(Random random, int max)
    {
        var v = random.Next(1, max + 1);
        return random.Next(2) == 0 ? v : -v;
    }

    // Two different values of the source, accepted by the optional filter - drawn again until they fit.
    private static (int, int) Distinct(Random random, Func<int> source, Func<int, int, bool>? accept = null)
    {
        while (true)
        {
            int a = source(), b = source();
            if (a != b && (accept?.Invoke(a, b) ?? true)) return (a, b);
        }
    }
}
