using eqprenex.Language;
using System.Security.Cryptography;

namespace eqprenex.FormulaGeneration
{
    public class FormulaGenerator
    {
        private Random rng;

        private Variable[] GetVariableArray(VariableGenerator gen, int n)
        {
            var result = new Variable[n];
            for (int i = 0; i < n; i++)
                result[i] = gen.Next();
            return result;
        }

        public IFormula GenerateFormula(string quantifierString, int subformulas, int? seed)
        {
            ArgumentNullException.ThrowIfNull(quantifierString, nameof(quantifierString));
            if (quantifierString.Length == 0)
                throw new ArgumentException("empty quantifier string");
            if (subformulas < 1)
                throw new ArgumentException("only defined for at least 1 subformula");

            Q[] quantifiers = GetQuantifiers(quantifierString);

            rng = seed == null ? new() : new(seed.Value);

            int quantifierCount = quantifiers.Length;
            Variable[] qVars = GetVariableArray(new VariableGenerator('x'), quantifierCount);
            Variable[] freeVars = GetVariableArray(new VariableGenerator('y'), quantifierCount);

            if (subformulas == 1)
                return GenerateSubformula(freeVars, qVars, quantifiers);

            IFormula[] subs = new IFormula[subformulas];
            for (int i = 0; i < subformulas; i++)
            {
                subs[i] = GenerateSubformula(freeVars, qVars, quantifiers);
            }

            return new Equivalent(subs);
        }

        private Q[] GetQuantifiers(string quantifierString)
        {
            int count = quantifierString.Length;

            Q[] quantifiers = new Q[count];

            for (int i = 0; i < count; i++)
            {
                char ch = quantifierString[i];
                if (ch == 'e' || ch == 'E')
                {
                    quantifiers[i] = Q.Exists;
                }
                else if (ch == 'a' || ch == 'A')
                {
                    quantifiers[i] = Q.Forall;
                }
                else
                {
                    throw new ArgumentException($"invalid quantifier '{ch}', expected 'a' (forall) or 'e' (exists)");
                }
            }

            return quantifiers;
        }

        private IFormula GenerateSubformula(Variable[] freeVars, Variable[] qVars, Q[] quantifiers)
        {
            Variable[] vars = qVars.Concat(freeVars).ToArray();

            IFormula f = Generate2Sat(vars);

            for (int i = qVars.Length - 1; i >= 0; i--)
            {
                f = quantifiers[i] == Q.Exists ? new Exists(qVars[i], f) : new Forall(qVars[i], f);
            }

            return f;
        }

        public IFormula Generate2Sat(Variable[] vars)
        {
            int varCount = vars.Length;
            int clauseCount = varCount * 1;

            List<IFormula> clauses = [];
            for (int i = 0; i < clauseCount; i++)
            {
                clauses.Add(Generate2Clause(vars));
            }

            return new And(clauses.ToArray());
        }

        private IFormula Generate2Clause(Variable[] vars)
        {
            int varCount = vars.Length;

            (int i1, int i2) = Choose2DifferentIndices(varCount);

            IFormula v1 = vars[i1];
            if (rng.Next(2) == 0)
                v1 = new Not(v1);

            IFormula v2 = vars[i2];
            if (rng.Next(2) == 0)
                v2 = new Not(v2);

            return new Or(v1, v2);
        }

        /// <summary>
        /// Chooses two random numbers and returns them in order.
        /// </summary>
        /// <param name="max">Exclusive</param>
        /// <returns></returns>
        private (int, int) Choose2DifferentIndices(int max)
        {
            if (max < 2)
                throw new ArgumentException("at least 2 elements are needed to choose 2 randomly");

            int i1 = rng.Next(max);

            int i2 = i1;
            while (i2 == i1)
            {
                i2 = rng.Next(max);
            }

            if (i1 > i2)
            {
                int temp = i1;
                i1 = i2;
                i2 = temp;
            }

            return (i1, i2);
        }

        private enum Q
        {
            Forall, Exists
        }


        private class VariableGenerator
        {
            private char c;
            private int index = 1;

            public VariableGenerator(char c)
            {
                this.c = c;
            }

            public Variable Next()
            {
                Variable v = new(c.ToString() + index);
                index++;
                return v;
            }
        }
    }

}


