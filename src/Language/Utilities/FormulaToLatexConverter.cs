using eqprenex.Parsing;
using System.Text;
using System.Xml.Linq;

namespace eqprenex.Language.Utilities
{
    public class FormulaToLatexConverter
    {
        public string Convert(Scanner scanner, bool formatVariables)
        {
            var sb = new StringBuilder();

            Token token = scanner.Next();

            while (token.Kind_ != Token.Kind.Eof)
            {
                string s = token.Kind_ switch
                {
                    Token.Kind.Equiv => " \\leftrightarrow ",
                    Token.Kind.Implies => " \\rightarrow ",
                    Token.Kind.IsImpliedBy => " \\leftarrow ",
                    Token.Kind.Or => " \\lor ",
                    Token.Kind.And => " \\land ",
                    Token.Kind.Not => "\\neg ",
                    Token.Kind.Variable => GetStringRepresentation(token, formatVariables),
                    Token.Kind.LPar => "(",
                    Token.Kind.RPar => ")",
                    Token.Kind.Forall => "\\forall ",
                    Token.Kind.Exists => "\\exists ",
                    _ => throw new Exception("invalid token kind")
                };

                sb.Append(s);
                token = scanner.Next();
            }

            return sb.ToString();
        }

        private string GetStringRepresentation(Token variable, bool formatVariables)
        {
            string name = variable.Name;

            if (formatVariables)
            {
                string superscript;
                Variable baseVar;
                if (name.Length > 1 && name.EndsWith('p'))
                {
                    superscript = "+";
                    baseVar = new Variable(name[..(name.Length - 1)]);
                }
                else if (name.Length > 1 && name.EndsWith('m'))
                {
                    superscript = "-";
                    baseVar = new Variable(name[..(name.Length - 1)]);
                }
                else
                {
                    superscript = "";
                    baseVar = new Variable(name);
                }

                string stem = baseVar.Stem;
                string subscript = baseVar.Index;

                var sb = new StringBuilder();
                sb.Append(stem);
                if (subscript.Length > 0)
                {
                    sb.Append('_')
                        .Append(subscript.Length > 1 ? $"{{{subscript}}}" : subscript); // LaTeX needs braces for more than one digit
                }
                if (superscript.Length > 0)
                {
                    sb.Append('^')
                        .Append(superscript);
                }

                return sb.ToString();
            }
            else
            {
                return name;
            }
        }


    }
}
