using eqprenex.Language;
using System.Security.Cryptography;

namespace eqprenex.FormulaGeneration
{
    public class FormulaGenerator
    {
        private Random rng;
        private VariableGenerator gen;

        private Variable[] GetVariableArray(int n)
        {
            var result = new Variable[n];
            for (int i = 0; i < n; i++)
                result[i] = gen.Next();
            return result;
        }

        public IFormula GenerateFormula(int quantifiers, int subformulas, int? seed)
        {
            if (quantifiers < 2)
                throw new ArgumentException("only defined for at least 2 quantifiers per subformula");
            if (subformulas < 1)
                throw new ArgumentException("only defined for at least 1 subformula");

            rng = seed == null ? new() : new(seed.Value);
            gen = new();

            Variable[] qVars = GetVariableArray(quantifiers);
            Variable[] freeVars = GetVariableArray(quantifiers);

            if (subformulas == 1)
                return GenerateSubformula(freeVars, qVars);

            IFormula[] subs = new IFormula[subformulas];
            for (int i = 0; i < subformulas; i++)
            {
                subs[i] = GenerateSubformula(freeVars, qVars);
            }

            return new Equivalent(subs);
        }

        private IFormula GenerateSubformula(Variable[] freeVars, Variable[] qVars)
        {
            Variable[] vars = qVars.Concat(freeVars).ToArray();

            IFormula f = Generate3Sat(vars);

            for (int i = qVars.Length - 1; i >= 0; i--)
            {
                f = new Exists(qVars[i], f);
            }

            return f;
        }

        public IFormula Generate3Sat(Variable[] vars)
        {
            int varCount = vars.Length;
            int clauseCount = (int)Math.Round(varCount * 4.26);

            List<IFormula> clauses = [];
            for (int i = 0; i < clauseCount; i++)
            {
                clauses.Add(GenerateClause(vars));
            }

            return new And(clauses.ToArray());
        }

        private IFormula GenerateClause(Variable[] vars)
        {
            int varCount = vars.Length;

            (int i1, int i2, int i3) = Choose3DifferentIndices(varCount);

            IFormula v1 = vars[i1];
            if (rng.Next(2) == 0)
                v1 = new Not(v1);

            IFormula v2 = vars[i2];
            if (rng.Next(2) == 0)
                v2 = new Not(v2);

            IFormula v3 = vars[i3];
            if (rng.Next(2) == 0)
                v3 = new Not(v3);

            return new Or(v1, v2, v3);
        }

        /// <summary>
        /// Max is exclusive.
        /// </summary>
        /// <param name="max"></param>
        /// <returns></returns>
        private (int, int, int) Choose3DifferentIndices(int max)
        {
            if (max < 3)
                throw new ArgumentException("at least 3 elements are needed to choose 3 randomly");

            int i1 = rng.Next(max);

            int i2 = i1;
            while (i2 == i1)
            {
                i2 = rng.Next(max);
            }

            int i3 = i1;
            while (i3 == i1 || i3 == i2)
            {
                i3 = rng.Next(max);
            }

            if (i1 > i2)
            {
                int temp = i1;
                i1 = i2;
                i2 = temp;
            }
            if (i2 > i3)
            {
                int temp = i2;
                i2 = i3;
                i3 = temp;
            }
            if (i1 > i2)
            {
                int temp = i1;
                i1 = i2;
                i2 = temp;
            }

            return (i1, i2, i3);
        }
    }

}


