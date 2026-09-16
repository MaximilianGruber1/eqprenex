using eqprenex.Parsing;

namespace eqprenex.Language.Utilities
{
    public class VariableOccurenceCounter
    {
        public int Count(Scanner scanner)
        {
            Token token = scanner.Next();
            int total = 0;

            while (token.Kind_ != Token.Kind.Eof)
            {
                if (token.Kind_ == Token.Kind.Variable)
                {
                    total++;
                }

                token = scanner.Next();
            }

            return total;
        }
    }
}
