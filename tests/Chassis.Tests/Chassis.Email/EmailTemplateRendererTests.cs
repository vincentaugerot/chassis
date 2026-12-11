using Chassis.Email;

namespace Chassis.Email.Tests;

// The tests of the package Chassis.Email live here: dotnet hardslice check runs only the test projects of tests/ (ExtractionGuard).
public sealed class EmailTemplateRendererTests
{
    private static readonly EmailLayout Layout = new("Lefebvre Location", "#c2410c", "1 rue du Port\n44000 Nantes");

    private static RenderedEmail Render(string subject, string body, Dictionary<string, object?> data) =>
        new EmailTemplateRenderer().Render(subject, body, data, Layout);

    [Fact]
    public void Renders_the_variables_of_the_subject_and_of_the_body_into_HTML_and_text()
    {
        var email = Render(
            "Invitation à rejoindre {{ entreprise }}",
            "Bonjour {{ nom }},\n\n[Accepter l'invitation]({{ lien }})\n\nÀ bientôt.",
            new() { ["entreprise"] = "Lefebvre", ["nom"] = "Camille", ["lien"] = "https://lefebvre.test/invitation?jeton=a_b-c" });

        email.Subject.ShouldBe("Invitation à rejoindre Lefebvre");
        email.Html.ShouldContain("<p>Bonjour Camille,</p>");
        email.Html.ShouldContain("<a href=\"https://lefebvre.test/invitation?jeton=a_b-c\">Accepter l'invitation</a>");
        email.Html.ShouldContain("border-top:4px solid #c2410c");
        email.Html.ShouldContain("<title>Invitation à rejoindre Lefebvre</title>");
        email.Text.ShouldBe(
            "Lefebvre Location\n\nBonjour Camille,\n\nAccepter l'invitation : https://lefebvre.test/invitation?jeton=a_b-c\n\nÀ bientôt.\n\n--\n1 rue du Port\n44000 Nantes\n");
    }

    [Fact]
    public void Reads_the_members_of_a_value()
    {
        var email = Render("{{ client.nom }}", "Bonjour {{ client.nom }} de {{ client.ville }}.",
            new() { ["client"] = new Dictionary<string, object?> { ["nom"] = "Durand", ["ville"] = "Nantes" } });

        email.Subject.ShouldBe("Durand");
        email.Html.ShouldContain("<p>Bonjour Durand de Nantes.</p>");
    }

    // A name chosen by a person stays text: never a link, an emphasis nor HTML.
    [Fact]
    public void Escapes_the_Markdown_and_the_HTML_of_a_value_in_the_HTML()
    {
        var email = Render("Sujet", "Bonjour {{ nom }}.",
            new() { ["nom"] = "[gagner](https://example.com) *vite* <script>alert(1)</script>" });

        email.Html.ShouldContain("<p>Bonjour [gagner](https://example.com) *vite* &lt;script&gt;alert(1)&lt;/script&gt;.</p>");
        email.Html.ShouldNotContain("<a href=\"https://example.com\"");
        email.Html.ShouldNotContain("<script>");
        email.Text.ShouldContain("Bonjour [gagner](https://example.com) *vite* <script>alert(1)</script>.");
    }

    [Fact]
    public void Escapes_the_raw_HTML_of_a_template_and_the_layout()
    {
        var email = new EmailTemplateRenderer().Render("A <b>sujet</b>", "<img src=x onerror=alert(1)>", new Dictionary<string, object?>(),
            new EmailLayout("Lefebvre & <Fils>", "#c2410c"));

        email.Html.ShouldNotContain("<img");
        email.Html.ShouldContain("Lefebvre &amp; &lt;Fils&gt;");
        email.Html.ShouldContain("<title>A &lt;b&gt;sujet&lt;/b&gt;</title>");
    }

    [Fact]
    public void Renders_an_unknown_or_missing_variable_as_nothing()
    {
        Render("Bonjour {{ inconnu }}{{ vide }}", "Corps", new() { ["vide"] = null }).Subject.ShouldBe("Bonjour");
    }

    // The sandbox reaches only the data: a template edited by the manager never reads an object of .NET, which Fluid would open.
    [Fact]
    public void Refuses_an_object_of_NET_in_the_data()
    {
        Should.Throw<ArgumentException>(() => Render("{{ fichier.FullName }}", "Corps", new() { ["fichier"] = new FileInfo("/etc/passwd") }))
            .Message.ShouldStartWith("A value of an e-mail is text, a number, a boolean or a dictionary of them, never a FileInfo.");
        Should.Throw<ArgumentException>(() => Render("Sujet", "Corps",
            new() { ["client"] = new Dictionary<string, object?> { ["fichier"] = new FileInfo("/etc/passwd") } }));
    }

    [Fact]
    public void Renders_numbers_and_booleans()
    {
        Render("{{ jours }} jours{% if urgent %}, urgent{% endif %}", "Corps", new() { ["jours"] = 7, ["urgent"] = true })
            .Subject.ShouldBe("7 jours, urgent");
    }

    [Fact]
    public void Puts_the_subject_on_one_line()
    {
        Render("Bonjour\n  {{ nom }}  ", "Corps", new() { ["nom"] = "Camille" }).Subject.ShouldBe("Bonjour Camille");
    }

    [Fact]
    public void Refuses_a_template_that_does_not_parse_and_a_color_that_is_not_one()
    {
        Should.Throw<EmailTemplateException>(() => Render("Sujet", "{% if nom %}Bonjour", []))
            .Message.ShouldStartWith("The body of the template does not parse:");
        Should.Throw<ArgumentException>(() => new EmailTemplateRenderer().Render("Sujet", "Corps", new Dictionary<string, object?>(),
            new EmailLayout("Lefebvre", "orange; background:url(x)")));
    }

    // The logo in place of the name at the top of the HTML, the name as its alternative text; the text keeps the name.
    [Fact]
    public void Shows_the_logo_at_the_top_of_the_HTML_with_the_name_as_its_alternative_text()
    {
        var email = new EmailTemplateRenderer().Render("Sujet", "Corps", new Dictionary<string, object?>(),
            Layout with { Name = "Lefebvre & Fils", Logo = new Uri("https://lefebvre.test/api/settings/logo?v=abc&x=1") });

        email.Html.ShouldContain("""<img src="https://lefebvre.test/api/settings/logo?v=abc&amp;x=1" alt="Lefebvre &amp; Fils" height="48" """);
        email.Html.ShouldNotContain(">Lefebvre &amp; Fils</td>");
        email.Text.ShouldStartWith("Lefebvre & Fils\n");
    }

    [Fact]
    public void Shows_the_name_at_the_top_without_logo()
    {
        var email = Render("Sujet", "Corps", []);

        email.Html.ShouldNotContain("<img");
        email.Html.ShouldContain(">Lefebvre Location</td>");
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:image/png;base64,AAAA")]
    [InlineData("file:///etc/passwd")]
    public void Refuses_a_logo_that_is_not_an_address_in_http_or_https(string logo)
    {
        Should.Throw<ArgumentException>(() => new EmailTemplateRenderer().Render("Sujet", "Corps", new Dictionary<string, object?>(),
            Layout with { Logo = new Uri(logo) }));
    }
}
