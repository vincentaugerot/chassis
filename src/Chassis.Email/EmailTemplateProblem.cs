using System.Text.RegularExpressions;

namespace Chassis.Email;

// The part of a template: its subject or its body.
public enum EmailTemplatePart
{
    Subject,
    Body,
}

// Why a template does not render, for the person who writes it, in French: a tag left open, an unknown variable or filter. The
// message of Fluid is translated when it is a known one, and given as Fluid writes it otherwise.
public sealed record EmailTemplateProblem(EmailTemplatePart Part, string Message);

// The messages of Fluid translated into French, with the line and the column of the error when Fluid gives them.
internal static partial class EmailTemplateMessages
{
    public static string Of(Exception exception) => exception switch
    {
        FileNotFoundException => "Un modèle d'e-mail n'inclut pas d'autre modèle : retirez « include » ou « render ».",
        _ => Of(exception.Message),
    };

    public static string Of(string fluidMessage)
    {
        // Fluid adds the source after its message, on the next lines: the editor already shows it.
        var message = fluidMessage.ReplaceLineEndings("\n").Split('\n')[0].Trim();
        var position = "";
        if (Position().Match(message) is { Success: true } at)
        {
            position = $" (ligne {at.Groups["line"].Value}, colonne {at.Groups["column"].Value})";
            message = message[..at.Index].TrimEnd();
        }

        var french = message switch
        {
            _ when UndefinedVariable().Match(message) is { Success: true } m =>
                $"La variable « {m.Groups["name"].Value} » n'existe pas dans ce modèle : choisissez-en une de la liste.",
            _ when UndefinedFilter().Match(message) is { Success: true } m => $"Le filtre « {m.Groups["name"].Value} » n'existe pas.",
            _ when WrongArguments().Match(message) is { Success: true } m =>
                $"Le filtre « {m.Groups["name"].Value} » attend {m.Groups["expected"].Value} argument(s), il en reçoit {m.Groups["given"].Value}.",
            _ when EndOfTagExpected().Match(message) is { Success: true } m => $"La balise doit se fermer par « {m.Groups["end"].Value} ».",
            _ when Expected().Match(message) is { Success: true } m => $"« {m.Groups["what"].Value} » est attendu.",
            _ when UnknownTag().Match(message) is { Success: true } m => $"La balise « {m.Groups["tag"].Value} » n'existe pas.",
            _ when InvalidTag().Match(message) is { Success: true } m => $"La balise « {m.Groups["tag"].Value} » est incomplète ou mal écrite.",
            _ when message.StartsWith("An identifier was expected after the '|' sign", StringComparison.Ordinal) =>
                "Un nom de filtre est attendu après « | ».",
            _ when message.StartsWith("A value was expected", StringComparison.Ordinal) => "Une valeur est attendue.",
            _ => $"Le modèle ne se lit pas : {message}.",
        };
        return position.Length == 0 ? french : french[..^1] + position + ".";
    }

    [GeneratedRegex(@"\s*at \((?<line>\d+):(?<column>\d+)\)\s*$")]
    private static partial Regex Position();

    [GeneratedRegex("^Undefined variable '(?<name>.+)'$")]
    private static partial Regex UndefinedVariable();

    [GeneratedRegex("^Undefined filter '(?<name>.+)'$")]
    private static partial Regex UndefinedFilter();

    [GeneratedRegex(@"^Wrong number of arguments for '(?<name>.+)' \(given (?<given>\d+), expected (?<expected>\d+)\)$")]
    private static partial Regex WrongArguments();

    [GeneratedRegex("^End of tag '(?<end>.+)' was expected$")]
    private static partial Regex EndOfTagExpected();

    [GeneratedRegex("^'(?<what>.+)' was expected$")]
    private static partial Regex Expected();

    [GeneratedRegex("^Unknown tag '(?<tag>.+)'$")]
    private static partial Regex UnknownTag();

    [GeneratedRegex("^Invalid '(?<tag>.+)' tag$")]
    private static partial Regex InvalidTag();
}
