using eqprenex.Language;

namespace eqprenex.PolynomialPrenexing
{
    /// <summary>
    /// Implements the polynomial prenexing approach described in the paper.
    /// </summary>
    public class PolynomialPrenexer
    {
        private readonly SmallTGenerator smallTGenerator = new();

        /// <summary>
        /// Skips prenexed quantifiers and generates T_exists according to Definition 5. T_exists and the initial formula are equisatisfiable. This method is used to prenex a formula for Limboole.
        /// </summary>
        /// <param name="formula"></param>
        /// <returns></returns>
        public IFormula Prenex(IFormula formula)
        {
            var unavailableVariables = ComputeVariables(formula);
            var varGenerator = new PolVariableGenerator(unavailableVariables);

            var prefixFormula = new PrefixFormula(formula);
            var inner = prefixFormula.Inner;
            var result = GenerateBigTRecursive(inner, forall: false, varGenerator);
            var newInner = result.Formula;

            // Without a prefix, the variables N can stay free. Behind a prefix they may depend on its variables, so they must be bound there.
            if (prefixFormula.HasPrefix && result.N.Any())
            {
                newInner = new Exists(result.N, newInner);
            }

            prefixFormula.ReplaceInner(newInner);

            return prefixFormula.Formula;
        }


        private Result GenerateBigTRecursive(IFormula phi, bool forall, PolVariableGenerator varGenerator)
        {
            if (IsBoolean(phi))
            {
                return new Result(phi, []);
            }

            var smallTResult = smallTGenerator.GenerateSmallT(phi, forall, varGenerator);
            IFormula psi = smallTResult.Formula;
            IEnumerable<Variable> pPhi = smallTResult.P;
            IEnumerable<Variable> nPhi = smallTResult.N;

            Result TPsiResult = GenerateBigTRecursive(psi, !forall, varGenerator);
            IFormula TPsi = TPsiResult.Formula;
            IEnumerable<Variable> nPsi = TPsiResult.N;

            IEnumerable<Variable> quantifiedVariables = [.. pPhi, .. nPsi];

            IFormula resultFormula = forall ?
                new Exists(quantifiedVariables, TPsi) :
                new Forall(quantifiedVariables, TPsi);

            return new Result(resultFormula, nPhi);
        }

        private HashSet<Variable> ComputeVariables(IFormula phi)
        {
            if (phi is Variable v)
            {
                return [v];
            }
            else if (phi is Quantifier q)
            {
                var vars = ComputeVariables(q.Inner);
                vars.Add(q.Variable);
                return vars;
            }
            else if (phi is Not n)
            {
                return ComputeVariables(n.Inner);
            }
            else if (phi is BinaryOperator b)
            {
                var vars = ComputeVariables(b.Left);
                vars.UnionWith(ComputeVariables(b.Right));
                return vars;
            }
            else
            {
                throw new Exception("impossible case");
            }
        }

        /// <summary>
        /// Checks whether the formula contains any quantifiers
        /// </summary>
        /// <param name="formula"></param>
        /// <returns></returns>
        private bool IsBoolean(IFormula formula)
        {
            if (formula is Variable)
            {
                return true;
            }
            else if (formula is Quantifier)
            {
                return false;
            }
            else if (formula is Not n)
            {
                return IsBoolean(n.Inner);
            }
            else if (formula is BinaryOperator b)
            {
                return IsBoolean(b.Left) && IsBoolean(b.Right);
            }
            else
            {
                throw new Exception("impossible case");
            }
        }


        private class Result(IFormula formula, IEnumerable<Variable> n)
        {
            public IFormula Formula { get; set; } = formula;
            public IEnumerable<Variable> N { get; set; } = n;
        }


        private class PrefixFormula
        {
            private IFormula formula;
            private Quantifier? quantifierBeforeMatrix;

            public IFormula Formula => formula;

            public bool HasPrefix => quantifierBeforeMatrix != null;

            /// <summary>
            /// The formula inside the already prenexed quantifiers.
            /// </summary>
            public IFormula Inner
            {
                get
                {
                    if (quantifierBeforeMatrix == null)
                    {
                        return formula;
                    }
                    else
                    {
                        return quantifierBeforeMatrix.Inner;
                    }
                }
            }

            /// <summary>
            /// Replaces the formula inside the already prenexed quantifiers with a new formula. Must only be called once per object.
            /// </summary>
            /// <param name="f"></param>
            public void ReplaceInner(IFormula f)
            {
                if (quantifierBeforeMatrix == null)
                {
                    formula = f;
                }
                else
                {
                    quantifierBeforeMatrix.Inner = f;
                }
            }

            public PrefixFormula(IFormula formula)
            {
                this.formula = formula;

                if (formula is Quantifier q)
                {
                    Quantifier cur = q;

                    while (cur.Inner is Quantifier qq)
                    {
                        cur = qq;
                    }

                    quantifierBeforeMatrix = cur;
                }
                else
                {
                    quantifierBeforeMatrix = null;
                }
            }
        }
    }


}