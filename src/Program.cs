using eqprenex.ExponentialPrenexing;
using eqprenex.Language;
using eqprenex.Parsing;
using eqprenex.PolynomialPrenexing;
using System.Reflection.Emit;
using System.Runtime.Intrinsics.Wasm;
using System.CommandLine;
using eqprenex.FormulaGeneration;
using eqprenex.Language.Utilities;


public partial class Program
{
    

    public static int Main(string[] args)
    {
        var rootCommand = new RootCommand("prenex qbf formulas");

        // pol
        var polCommand = new Command(
            "pol",
            "prenex a formula using the polynomial approach");

        var polInput = new Argument<FileInfo?>("input")
        {
            Description = "input file",
            Arity = ArgumentArity.ZeroOrOne
        };

        var polOutput = new Option<FileInfo?>("-o")
        {
            Description = "output file"
        };

        polCommand.Add(polInput);
        polCommand.Add(polOutput);

        polCommand.SetAction(parseResult =>
        {
            try
            {
                var input = parseResult.GetValue(polInput);
                var output = parseResult.GetValue(polOutput);

                RunPol(input, output);

                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error: {ex.Message}");
                return 1;
            }
        });

        rootCommand.Add(polCommand);


        // exp
        var expCommand = new Command(
            "exp",
            "prenex a formula using the exponential approach");

        var expInput = new Argument<FileInfo?>("input")
        {
            Description = "input file",
            Arity = ArgumentArity.ZeroOrOne
        };

        var expOutput = new Option<FileInfo?>("-o")
        {
            Description = "output file"
        };

        expCommand.Add(expInput);
        expCommand.Add(expOutput);

        expCommand.SetAction(parseResult =>
        {
            try
            {
                var input = parseResult.GetValue(expInput);
                var output = parseResult.GetValue(expOutput);

                RunExp(input, output);

                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error: {ex.Message}");
                return 1;
            }
        });

        rootCommand.Add(expCommand);


        // gen
        var genCommand = new Command(
            "gen",
            "generate a test formula");
        rootCommand.Add(genCommand);

        var genQ = new Argument<string>("q")
        {
            Description = "quantifiers, 'a' for forall and 'e' for exists (upper or lower case), e.g. 'aee'"
        };
        genCommand.Add(genQ);
        
        var genS = new Argument<int>("s")
        {
            Description = "number of subformulas"
        };
        genCommand.Add(genS);

        var genSeed = new Option<int?>("-s", "--seed")
        {
            Description = "seed"
        };
        genCommand.Add(genSeed);

        var genOutput = new Option<FileInfo?>("-o", "--output")
        {
            Description = "output file"
        };
        genCommand.Add(genOutput);

        genCommand.SetAction(parseResult =>
        {
            try
            {
                string q = parseResult.GetValue(genQ);
                int s = parseResult.GetValue(genS);
                FileInfo? output = parseResult.GetValue(genOutput);
                int? seed = parseResult.GetValue(genSeed);

                RunGen(q, s, output, seed);

                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error: {ex.Message}");
                return 1;
            }
        });


        // latex
        var latexCommand = new Command(
            "latex",
            "convert a formula to latex");
        rootCommand.Add(latexCommand);

        var latexInput = new Argument<FileInfo?>("input")
        {
            Description = "input file",
            Arity = ArgumentArity.ZeroOrOne
        };

        var latexOutput = new Option<FileInfo?>("-o")
        {
            Description = "output file"
        };

        var latexFormatVariables = new Option<bool>("-f", "--format-Variables")
        {
            Description = "formats trailing 'p' and 'm' as ^+ and ^- and indices as subscripts"
        };

        latexCommand.Add(latexInput);
        latexCommand.Add(latexOutput);
        latexCommand.Add(latexFormatVariables);

        latexCommand.SetAction(parseResult =>
        {
            try
            {
                var input = parseResult.GetValue(latexInput);
                var output = parseResult.GetValue(latexOutput);
                var formatVariables = parseResult.GetValue(latexFormatVariables);

                RunLatex(input, output, formatVariables);

                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error: {ex.Message}");
                return 1;
            }
        });

        var lenCommand = new Command(
            "len",
            "count the number of variable occurences of a formula");
        rootCommand.Add(lenCommand);

        var lenInput = new Argument<FileInfo?>("input")
        {
            Description = "input file",
            Arity = ArgumentArity.ZeroOrOne
        };

        var lenOutput = new Option<FileInfo?>("-o")
        {
            Description = "output file"
        };

        lenCommand.Add(lenInput);
        lenCommand.Add(lenOutput);

        lenCommand.SetAction(parseResult =>
        {
            try
            {
                var input = parseResult.GetValue(lenInput);
                var output = parseResult.GetValue(lenOutput);

                RunLen(input, output);

                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error: {ex.Message}");
                return 1;
            }
        });


        return rootCommand.Parse(args).Invoke();
    }

    private static void RunPol(FileInfo? input, FileInfo? output)
    {
        using TextReader reader = input is null
            ? Console.In
            : input.OpenText();

        string fileText = reader.ReadToEnd();

        IFormula formula = new Parser(new Scanner(fileText)).Parse();
        IFormula prenexedFormula = new PolynomialPrenexer().Prenex(formula);
        string result = prenexedFormula.ToString()!;

        using TextWriter writer = output is null
            ? Console.Out
            : new StreamWriter(output.FullName);

        writer.WriteLine(result);
    }

    private static void RunExp(FileInfo? input, FileInfo? output)
    {
        using TextReader reader = input is null
            ? Console.In
            : input.OpenText();

        string fileText = reader.ReadToEnd();

        IFormula formula = new Parser(new Scanner(fileText)).Parse();
        IFormula prenexedFormula = new ExponentialPrenexer().Prenexed(formula);
        string result = prenexedFormula.ToString()!;

        using TextWriter writer = output is null
            ? Console.Out
            : new StreamWriter(output.FullName);

        writer.WriteLine(result);
    }

    private static void RunGen(string quantifierString, int subformulas, FileInfo? output, int? seed)
    {
        FormulaGenerator generator = new();
        IFormula formula = generator.GenerateFormula(quantifierString, subformulas, seed);
        string fString = formula.ToString()!;

        using TextWriter writer = output is null
            ? Console.Out
            : new StreamWriter(output.FullName);

        writer.WriteLine(fString);
    }

    private static void RunLatex(FileInfo? input, FileInfo? output, bool formatQuantifiers)
    {
        using TextReader reader = input is null
            ? Console.In
            : input.OpenText();

        string fileText = reader.ReadToEnd();

        string result = new FormulaToLatexConverter().Convert(new Scanner(fileText), formatQuantifiers);

        using TextWriter writer = output is null
            ? Console.Out
            : new StreamWriter(output.FullName);

        writer.WriteLine(result);
    }

    private static void RunLen(FileInfo? input, FileInfo? output)
    {
        using TextReader reader = input is null
            ? Console.In
            : input.OpenText();

        string fileText = reader.ReadToEnd();

        int result = new VariableOccurenceCounter().Count(new Scanner(fileText));

        using TextWriter writer = output is null
            ? Console.Out
            : new StreamWriter(output.FullName);

        writer.WriteLine(result);
    }
}
