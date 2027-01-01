using eqprenex.ExponentialPrenexing;
using eqprenex.Language;
using eqprenex.Parsing;
using eqprenex.PolynomialPrenexing;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace eqprenex.Tests
{
    /// <summary>
    /// Checks the meaning of prenexed formulas by evaluating them for all assignments, not their exact text.
    /// </summary>
    public class SemanticsTest
    {
        private static readonly string[] names = ["a", "a1", "a2", "ap", "b", "p1"];

        [Theory]
        [InlineData("(?a a & a) & !a")]
        [InlineData("#b (?b b & b)")]
        [InlineData("((?a a & ?a !a) & a1) & !a1")]
        [InlineData("#a a <-> ?a2 a1")]
        [InlineData("?c ?c c & g")]
        [InlineData("#b !#d (b <-> d)")]
        [InlineData("#a (?x (x <-> a) & (b | !b))")]
        [InlineData("#a ?b (a <-> b)")]
        public void KnownCases(string formula)
        {
            Check(formula);
        }

        [Fact]
        public void RandomFormulas()
        {
            var rng = new Random(0);
            for (int i = 0; i < 2000; i++)
            {
                int quantifiers = 3;
                Check(RandomFormula(rng, 4, ref quantifiers).ToString()!, maxVariables: 11); // evaluation is exponential in the number of variables
            }
        }

        private static void Check(string formula, int maxVariables = int.MaxValue)
        {
            // the prenexers change their input, so it is parsed again each time
            IFormula original = Parse(formula);
            IFormula exp = new ExponentialPrenexer().Prenexed(Parse(formula));
            IFormula pol = new PolynomialPrenexer().Prenex(Parse(formula));

            Assert.True(IsPrenex(exp), $"exponential result is not prenex: {formula}");
            Assert.True(IsPrenex(pol), $"polynomial result is not prenex: {formula}");

            // exponential: logically equivalent
            if (CountVariables(exp) <= maxVariables)
                Assert.False(IsSatisfiable(new Not(new Equivalent(original, exp))), $"not equivalent: {formula} and {exp}");
            // polynomial: only equisatisfiable (Theorem 9)
            if (CountVariables(pol) <= maxVariables)
                Assert.True(IsSatisfiable(original) == IsSatisfiable(pol), $"not equisatisfiable: {formula} and {pol}");
        }

        private static int CountVariables(IFormula f)
        {
            var variables = new HashSet<string>();
            CollectFreeVariables(f, [], variables);
            while (f is Quantifier q)
            {
                variables.Add(q.Variable.Name);
                f = q.Inner;
            }
            return variables.Count;
        }

        private static IFormula Parse(string s) => new Parser(new Scanner(s)).Parse();

        private static IFormula RandomFormula(Random rng, int depth, ref int quantifiers)
        {
            int kind = rng.Next(10);
            if (depth == 0 || kind == 0)
                return new Variable(names[rng.Next(names.Length)]);

            if (kind <= 4 && quantifiers > 0)
            {
                quantifiers--;
                var v = new Variable(names[rng.Next(names.Length)]);
                IFormula inner = RandomFormula(rng, depth - 1, ref quantifiers);
                return rng.Next(2) == 0 ? new Exists(v, inner) : new Forall(v, inner);
            }
            if (kind == 5)
                return new Not(RandomFormula(rng, depth - 1, ref quantifiers));

            IFormula left = RandomFormula(rng, depth - 1, ref quantifiers);
            IFormula right = RandomFormula(rng, depth - 1, ref quantifiers);
            return rng.Next(6) switch
            {
                0 => new And(left, right),
                1 => new Or(left, right),
                2 => new Implies(left, right),
                3 => new IsImpliedBy(left, right),
                _ => new Equivalent(left, right)
            };
        }

        private static bool IsPrenex(IFormula f)
        {
            while (f is Quantifier q)
                f = q.Inner;
            return !ContainsQuantifier(f);
        }

        private static bool ContainsQuantifier(IFormula f) => f switch
        {
            Quantifier => true,
            Not n => ContainsQuantifier(n.Inner),
            BinaryOperator b => ContainsQuantifier(b.Left) || ContainsQuantifier(b.Right),
            _ => false
        };

        private static bool IsSatisfiable(IFormula f)
        {
            var free = new HashSet<string>();
            CollectFreeVariables(f, [], free);
            return IsSatisfiable(f, free.ToList(), 0, []);
        }

        private static bool IsSatisfiable(IFormula f, List<string> free, int i, Dictionary<string, bool> assignment)
        {
            if (i == free.Count)
                return Evaluate(f, assignment);

            foreach (bool value in new[] { false, true })
            {
                assignment[free[i]] = value;
                if (IsSatisfiable(f, free, i + 1, assignment))
                    return true;
            }
            return false;
        }

        private static void CollectFreeVariables(IFormula f, HashSet<string> bound, HashSet<string> free)
        {
            if (f is Variable v)
            {
                if (!bound.Contains(v.Name))
                    free.Add(v.Name);
            }
            else if (f is Quantifier q)
            {
                CollectFreeVariables(q.Inner, [.. bound, q.Variable.Name], free);
            }
            else if (f is Not n)
            {
                CollectFreeVariables(n.Inner, bound, free);
            }
            else if (f is BinaryOperator b)
            {
                CollectFreeVariables(b.Left, bound, free);
                CollectFreeVariables(b.Right, bound, free);
            }
        }

        private static bool Evaluate(IFormula f, Dictionary<string, bool> assignment)
        {
            switch (f)
            {
                case Variable v:
                    return assignment[v.Name];
                case Not n:
                    return !Evaluate(n.Inner, assignment);
                case And a:
                    return Evaluate(a.Left, assignment) && Evaluate(a.Right, assignment);
                case Or o:
                    return Evaluate(o.Left, assignment) || Evaluate(o.Right, assignment);
                case Implies i:
                    return !Evaluate(i.Left, assignment) || Evaluate(i.Right, assignment);
                case IsImpliedBy i:
                    return Evaluate(i.Left, assignment) || !Evaluate(i.Right, assignment);
                case Equivalent e:
                    return Evaluate(e.Left, assignment) == Evaluate(e.Right, assignment);
                case Quantifier q:
                    string name = q.Variable.Name;
                    bool isBoundOutside = assignment.TryGetValue(name, out bool outer);

                    assignment[name] = false;
                    bool result = Evaluate(q.Inner, assignment);
                    if (result != q is Exists)
                    {
                        assignment[name] = true;
                        result = Evaluate(q.Inner, assignment);
                    }

                    if (isBoundOutside)
                        assignment[name] = outer;
                    else
                        assignment.Remove(name);
                    return result;
                default:
                    throw new Exception("impossible case");
            }
        }
    }
}
