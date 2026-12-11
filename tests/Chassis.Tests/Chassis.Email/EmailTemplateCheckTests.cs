using Chassis.Email;

namespace Chassis.Email.Tests;

// EmailTemplateRenderer.Check: why a template does not render, in French, for the editor of the admin.
public sealed class EmailTemplateCheckTests
{
    private static readonly Dictionary<string, object?> Data = new()
    {
        ["nom"] = "Camille",
        ["entreprise"] = "Lefebvre",
        ["client"] = new Dictionary<string, object?> { ["nom"] = "Durand" },
    };

    private static IReadOnlyList<EmailTemplateProblem> Check(string subject, string body) =>
        new EmailTemplateRenderer().Check(subject, body, Data);

    [Fact]
    public void Finds_nothing_in_a_template_that_renders()
    {
        Check("Bienvenue chez {{ entreprise }}", "Bonjour {{ nom | upcase }} de {{ client.nom }}.\n\n{% if nom %}Oui{% endif %}").ShouldBeEmpty();
    }

    [Fact]
    public void Accepts_the_variables_that_the_template_assigns_itself()
    {
        Check("Sujet", "{% assign prenom = nom %}{{ prenom }}").ShouldBeEmpty();
    }

    [Fact]
    public void Names_a_variable_that_the_template_does_not_declare()
    {
        var problem = Check("Sujet", "Bonjour {{ prenom }}").ShouldHaveSingleItem();

        problem.Part.ShouldBe(EmailTemplatePart.Body);
        problem.Message.ShouldBe("La variable « prenom » n'existe pas dans ce modèle : choisissez-en une de la liste.");
    }

    [Fact]
    public void Names_a_member_that_a_variable_does_not_have()
    {
        Check("{{ client.ville }}", "Corps").ShouldHaveSingleItem().Message.ShouldContain("« ville »");
    }

    [Fact]
    public void Gives_the_line_and_the_column_of_a_tag_left_open()
    {
        var problem = Check("Bonjour {{ nom }", "Corps").ShouldHaveSingleItem();

        problem.Part.ShouldBe(EmailTemplatePart.Subject);
        problem.Message.ShouldBe("La balise doit se fermer par « }} » (ligne 1, colonne 15).");
    }

    [Fact]
    public void Says_which_closing_tag_is_missing()
    {
        Check("Sujet", "{% if nom %}Oui").ShouldHaveSingleItem().Message.ShouldBe("« {% endif %} » est attendu (ligne 1, colonne 16).");
    }

    [Theory]
    [InlineData("{% foo %}", "La balise « foo » n'existe pas (ligne 1, colonne 7).")]
    [InlineData("{% if %}x{% endif %}", "La balise « if » est incomplète ou mal écrite (ligne 1, colonne 6).")]
    [InlineData("{{ nom | }}", "Un nom de filtre est attendu après « | » (ligne 1, colonne 9).")]
    [InlineData("{{ nom | inconnu }}", "Le filtre « inconnu » n'existe pas.")]
    [InlineData("{{ nom | append }}", "Le filtre « append » attend 1 argument(s), il en reçoit 0.")]
    [InlineData("{% include 'autre' %}", "Un modèle d'e-mail n'inclut pas d'autre modèle : retirez « include » ou « render ».")]
    public void Translates_the_errors_of_Fluid(string body, string message)
    {
        Check("Sujet", body).ShouldHaveSingleItem().Message.ShouldBe(message);
    }

    [Fact]
    public void Gives_the_message_of_Fluid_when_it_has_no_translation()
    {
        Check("Sujet", "{% raw %}").ShouldHaveSingleItem().Message.ShouldStartWith("Le modèle ne se lit pas : Not end tag found");
    }

    [Fact]
    public void Reports_the_subject_and_the_body_each()
    {
        Check("{{ a }}", "{{ b }}").Select(problem => problem.Part).ShouldBe([EmailTemplatePart.Subject, EmailTemplatePart.Body]);
    }

    [Fact]
    public void Renders_an_unknown_variable_as_nothing_when_sending()
    {
        new EmailTemplateRenderer().Render("Sujet {{ inconnu }}", "Corps", Data, new EmailLayout("Lefebvre", "#c2410c")).Subject.ShouldBe("Sujet");
    }
}
