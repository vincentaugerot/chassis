using System.Text;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using Fluid;
using Markdig;

namespace Chassis.Email;

// The look shared by every e-mail of an application: the name shown at the top, its main color, as #rrggbb, the footer, such as the
// address of the company, and the absolute address of a logo, in http or https, which the top of the HTML shows in place of the name,
// the name as its alternative text. Plain text, never HTML: the renderer encodes it.
public sealed record EmailLayout(string Name, string PrimaryColor, string? Footer = null, Uri? Logo = null);

// An e-mail rendered from its template, ready to send.
public sealed record RenderedEmail(string Subject, string Html, string Text);

// A template that does not parse, such as a tag left open: its message says where.
public sealed class EmailTemplateException(string message) : Exception(message);

// Renders the template of an e-mail: a subject and a body written in Markdown with Liquid variables, such as
// {{ nom }} or {{ client.nom }}, rendered by Fluid in its sandbox, which reaches only the data given, never an object of .NET. The
// body becomes HTML, inside the layout, and plain text. A value of the data is text, never Markdown nor HTML: its characters are
// escaped, so that a name such as "[gagner](https://...)" shows as written instead of becoming a link. The raw HTML of a template
// is escaped too.
public sealed partial class EmailTemplateRenderer
{
    private static readonly FluidParser Parser = new();

    private static readonly MarkdownPipeline Markdown = new MarkdownPipelineBuilder().DisableHtml().Build();

    // The options of Check: an unknown variable or filter is an error, where Render renders it as nothing, or its input as is.
    private static readonly TemplateOptions Strict = new TemplateOptionsBuilder().WithStrictVariables(true).WithStrictFilters(true).Build();

    // data: the values that the template reads, by name: text, numbers, booleans, and dictionaries of the same for a value with
    // members, such as client.nom.
    public RenderedEmail Render(string subjectTemplate, string bodyTemplate, IReadOnlyDictionary<string, object?> data, EmailLayout layout)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(layout);
        if (!HexColor().IsMatch(layout.PrimaryColor))
            throw new ArgumentException($"The color of the layout, {layout.PrimaryColor}, is not a color #rrggbb.", nameof(layout));
        if (layout.Logo is { } logo && (!logo.IsAbsoluteUri || (logo.Scheme != Uri.UriSchemeHttps && logo.Scheme != Uri.UriSchemeHttp)))
            throw new ArgumentException($"The logo of the layout, {logo}, is not an absolute address in http or https.", nameof(layout));

        var subject = Parse(subjectTemplate, "subject");
        var body = Parse(bodyTemplate, "body");

        // The subject is plain text on one line.
        var renderedSubject = Spaces().Replace(subject.Render(Context(data, escape: false), NullEncoder.Default), " ").Trim();
        var markdown = body.Render(Context(data, escape: true), NullEncoder.Default);
        var text = TextOf(markdown);

        return new RenderedEmail(
            renderedSubject,
            Html(renderedSubject, Markdig.Markdown.ToHtml(markdown, Markdown), layout),
            TextWithLayout(text, layout));
    }

    // Why the subject and the body of a template do not render with the data given, such as the examples of its variables, in French:
    // a tag left open, a variable or a filter that does not exist. Empty when both render. A variable read only in a branch that the
    // data never takes is not checked.
    public IReadOnlyList<EmailTemplateProblem> Check(string subjectTemplate, string bodyTemplate, IReadOnlyDictionary<string, object?> data)
    {
        ArgumentNullException.ThrowIfNull(data);
        List<EmailTemplateProblem> problems = [];
        if (ProblemOf(subjectTemplate, data, escape: false) is { } subject)
            problems.Add(new EmailTemplateProblem(EmailTemplatePart.Subject, subject));
        if (ProblemOf(bodyTemplate, data, escape: true) is { } body)
            problems.Add(new EmailTemplateProblem(EmailTemplatePart.Body, body));
        return problems;
    }

    private static string? ProblemOf(string source, IReadOnlyDictionary<string, object?> data, bool escape)
    {
        if (!Parser.TryParse(source ?? "", out var template, out var error))
            return EmailTemplateMessages.Of(error);
        try
        {
            template.Render(Context(data, escape, Strict), NullEncoder.Default);
            return null;
        }
        catch (Exception exception) when (exception is FluidException or LiquidException or InvalidOperationException or ArgumentException
            or FormatException or FileNotFoundException or DivideByZeroException or OverflowException)
        {
            return EmailTemplateMessages.Of(exception);
        }
    }

    private static IFluidTemplate Parse(string source, string part)
    {
        if (!Parser.TryParse(source ?? "", out var template, out var error))
            throw new EmailTemplateException($"The {part} of the template does not parse: {error}");
        return template;
    }

    private static TemplateContext Context(IReadOnlyDictionary<string, object?> data, bool escape, TemplateOptions? options = null)
    {
        var context = options is null ? new TemplateContext() : new TemplateContext(options);
        foreach (var (name, value) in data)
        {
            // A value left out renders as nothing, as an unknown variable does.
            if (ValueOf(value, escape) is { } known)
                context.SetValue(name, known);
        }
        return context;
    }

    // Text escaped for Markdown when it goes into the body, numbers and booleans as such, and dictionaries copied, which Fluid reads
    // by key. Nothing else: the sandbox holds only these values, never an object of .NET, whose members Fluid would read.
    private static object? ValueOf(object? value, bool escape) => value switch
    {
        null => null,
        string text => escape ? EscapeMarkdown(text) : text,
        bool or int or long or decimal or double => value,
        IReadOnlyDictionary<string, object?> members => members.ToDictionary(member => member.Key, member => ValueOf(member.Value, escape)),
        _ => throw new ArgumentException(
            $"A value of an e-mail is text, a number, a boolean or a dictionary of them, never a {value.GetType().Name}.", nameof(value)),
    };

    // Every ASCII punctuation character escaped with a backslash, which CommonMark reads back as the character itself, in a link
    // destination too: a value never opens a link, an emphasis or a heading.
    private static string EscapeMarkdown(string text)
    {
        var escaped = new StringBuilder(text.Length);
        foreach (var character in text)
        {
            if (char.IsAsciiLetterOrDigit(character) || !char.IsAscii(character) || char.IsWhiteSpace(character) || char.IsControl(character))
                escaped.Append(character);
            else
                escaped.Append('\\').Append(character);
        }

        return escaped.ToString();
    }

    // The Markdown as a reader of plain text sees it: a link of the template, [text](address), becomes "text : address", then the
    // escaped characters of the values come back as written. A value that looks like a link stays as written.
    private static string TextOf(string markdown) =>
        Escaped().Replace(
            MarkdownLink().Replace(markdown.ReplaceLineEndings("\n").Trim(), match => $"{match.Groups["text"].Value} : {match.Groups["address"].Value}"),
            "$1");

    private static string TextWithLayout(string text, EmailLayout layout) =>
        layout.Footer is { Length: > 0 } footer
            ? $"{layout.Name}\n\n{text}\n\n--\n{footer}\n"
            : $"{layout.Name}\n\n{text}\n";

    // A layout of tables and inline styles, which every client of e-mail reads, the main color on the top border and the links.
    private static string Html(string subject, string body, EmailLayout layout)
    {
        var color = layout.PrimaryColor;
        var footer = layout.Footer is { Length: > 0 } text
            ? $"""<tr><td style="padding:16px 32px 24px;font:12px/1.5 Arial,Helvetica,sans-serif;color:#64748b;border-top:1px solid #e2e8f0;">{Encode(text).ReplaceLineEndings("<br>")}</td></tr>"""
            : "";
        // The logo at the height of the name, its width following; the name stays its alternative text, for a client that blocks images.
        var top = layout.Logo is { } logo
            ? $"""<img src="{Encode(logo.AbsoluteUri)}" alt="{Encode(layout.Name)}" height="48" style="display:block;height:48px;width:auto;max-width:240px;border:0;font:600 18px/1.4 Arial,Helvetica,sans-serif;color:#0f172a;">"""
            : Encode(layout.Name);
        return $"""
            <!DOCTYPE html>
            <html lang="fr">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>{Encode(subject)}</title>
            <style>a {"{"} color: {color}; font-weight: 600; {"}"} p {"{"} margin: 0 0 16px; {"}"}</style>
            </head>
            <body style="margin:0;padding:0;background:#f1f5f9;">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#f1f5f9;">
            <tr><td align="center" style="padding:24px 12px;">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:560px;background:#ffffff;border-radius:10px;border-top:4px solid {color};">
            <tr><td style="padding:24px 32px 8px;font:600 18px/1.4 Arial,Helvetica,sans-serif;color:#0f172a;">{top}</td></tr>
            <tr><td style="padding:8px 32px 16px;font:16px/1.6 Arial,Helvetica,sans-serif;color:#0f172a;">{body}</td></tr>
            {footer}
            </table>
            </td></tr>
            </table>
            </body>
            </html>
            """;
    }

    // The characters that HTML reads, alone: the accents stay as written, in a page in UTF-8.
    private static string Encode(string text) =>
        text.Replace("&", "&amp;", StringComparison.Ordinal).Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal).Replace("\"", "&quot;", StringComparison.Ordinal);

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex HexColor();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"(?<!\\)\[(?<text>[^\]\n]+)(?<!\\)\]\((?<address>[^)\s]+)\)")]
    private static partial Regex MarkdownLink();

    [GeneratedRegex(@"\\([!-/:-@\[-`{-~])")]
    private static partial Regex Escaped();
}
