using Asisteer.Services;

namespace Asisteer.Tests;

public class CvFormFillTests
{
    private const string Cv = "Işıl Örnekoğlu\nGedik Üniversitesi - Bilgisayar Mühendisliği\nBeceriler: Python, SQL, Veri Analizi\nRulman titreşim verisi üzerinde bitirme projesi yaptım.\nhttps://github.com/ornek-kisi\nhttps://www.linkedin.com/in/ornek-kisi\nhttps://ornek.dev/projeler";

    [Fact]
    public void Links_go_to_github_and_the_other_list()
    {
        var pick = CvLinks.From(Cv + "\nhttps://github.com/ornek-kisi.\nhttps://github.com/ikinci-hesap");

        Assert.Equal("https://github.com/ornek-kisi", pick.GithubUrl);
        Assert.Contains("https://www.linkedin.com/in/ornek-kisi", pick.OtherLinks);
        Assert.Contains("https://ornek.dev/projeler", pick.OtherLinks);
        Assert.Contains("https://github.com/ikinci-hesap", pick.OtherLinks);
        Assert.DoesNotContain("https://github.com/ornek-kisi", pick.OtherLinks);
    }

    [Fact]
    public void Plain_profile_addresses_and_emails_are_separated()
    {
        var pick = CvLinks.From("GitHub: github.com/ornek-kisi\nLinkedIn: linkedin.com/in/ornek-kisi\nPosta: a.b@example.com");

        Assert.Equal("https://github.com/ornek-kisi", pick.GithubUrl);
        Assert.Equal(["https://linkedin.com/in/ornek-kisi"], pick.OtherLinks);
    }

    [Fact]
    public void Empty_text_has_no_links()
    {
        var pick = CvLinks.From("   ");
        Assert.Equal("", pick.GithubUrl);
        Assert.Empty(pick.OtherLinks);
    }

    [Fact]
    public void Third_person_summary_is_rewritten_from_the_document()
    {
        var goal = StudentVoice.Intro(
            "Gedik Üniversitesi",
            "Bilgisayar Mühendisliği",
            ["Python", "SQL"],
            "Sensör verisi üzerinde çalışmak isteyen bir öğrenci.",
            Cv);

        Assert.Equal("Gedik Üniversitesi Bilgisayar Mühendisliği öğrencisiyim. Python ve SQL alanlarında çalışmaktayım. Rulman titreşim verisi üzerinde bitirme projesi yaptım.", goal);
    }

    [Fact]
    public void First_person_text_that_stays_inside_the_document_is_kept()
    {
        const string spoken = "Gedik Üniversitesi Bilgisayar Mühendisliği öğrencisiyim. Rulman titreşim verisi üzerinde bitirme projesi yaptım. Python ve SQL alanlarında çalışmaktayım.";
        var goal = StudentVoice.Intro("Gedik Üniversitesi", "Bilgisayar Mühendisliği", ["Python", "SQL"], spoken, Cv);
        Assert.Contains("Gedik Üniversitesi Bilgisayar Mühendisliği öğrencisiyim.", goal);
        Assert.Contains("Rulman titreşim verisi üzerinde bitirme projesi yaptım.", goal);
        Assert.Contains("Python ve SQL alanlarında çalışmaktayım.", goal);
    }

    [Fact]
    public void Invented_first_person_claim_is_replaced()
    {
        var goal = StudentVoice.Intro(
            "Gedik Üniversitesi",
            "Bilgisayar Mühendisliği",
            ["Python"],
            "Bilgisayar Mühendisliği öğrencisiyim. Kubernetes ile beş yıl Google'da çalıştım.",
            Cv);

        Assert.Equal("Gedik Üniversitesi Bilgisayar Mühendisliği öğrencisiyim. Python alanlarında çalışmaktayım. Rulman titreşim verisi üzerinde bitirme projesi yaptım.", goal);
        Assert.DoesNotContain("Kubernetes", goal);
        Assert.DoesNotContain("Google", goal);
    }

    [Fact]
    public void Project_and_internship_lines_are_added_and_personal_lines_are_not()
    {
        const string cv = """
            Ayşe Yılmaz
            Gedik Üniversitesi Bilgisayar Mühendisliği
            Doğum Tarihi: 01.01.2000
            Adres: Örnek Mah. No 5
            Beceriler: Python, SQL
            Staj: Kent kart verisi üzerinde raporlama yaptım.
            Bitirme projesi: Rulman titreşim verisi analizi
            https://github.com/ornek-kisi
            """;

        var goal = StudentVoice.Intro("Gedik Üniversitesi", "Bilgisayar Mühendisliği", ["Python", "SQL"], "kısa", cv);

        Assert.Contains("Gedik Üniversitesi Bilgisayar Mühendisliği öğrencisiyim.", goal);
        Assert.Contains("Python ve SQL alanlarında çalışmaktayım.", goal);
        Assert.Contains("Kent kart verisi üzerinde raporlama yaptım.", goal);
        Assert.Contains("Bitirme projesi Rulman titreşim verisi analizi üzerinde çalışmaktayım.", goal);
        Assert.DoesNotContain("01.01.2000", goal);
        Assert.DoesNotContain("Örnek Mah", goal);
        Assert.DoesNotContain("github.com", goal);
        Assert.True(goal.Split('.', StringSplitOptions.RemoveEmptyEntries).Length >= 4);
    }

    [Fact]
    public void About_section_stays_and_ai_sentences_follow_after_a_blank_line()
    {
        const string cv = """
            Ayşe Yılmaz
            Hakkında
            Makine öğrenmesi ve veri görselleştirme ile ilgileniyorum. Takım çalışmalarında yer alıyorum.
            Eğitim
            Gedik Üniversitesi Bilgisayar Mühendisliği
            Beceriler: Python, SQL
            Bitirme projesi: Rulman titreşim verisi analizi
            """;

        var goal = StudentVoice.Intro(
            "Gedik Üniversitesi",
            "Bilgisayar Mühendisliği",
            ["Python", "SQL"],
            "Gedik Üniversitesi Bilgisayar Mühendisliği öğrencisiyim. Python ve SQL alanlarında çalışmaktayım.",
            cv);

        var parts = goal.Split("\n\n");
        Assert.Equal(2, parts.Length);
        Assert.Equal("Makine öğrenmesi ve veri görselleştirme ile ilgileniyorum. Takım çalışmalarında yer alıyorum.", parts[0]);
        Assert.Contains("öğrencisiyim", parts[1]);
        Assert.Contains("çalışmaktayım", parts[1]);
        Assert.Contains("Rulman titreşim verisi analizi üzerinde çalışmaktayım.", parts[1]);
        Assert.DoesNotContain("Hakkında", parts[0]);
    }

    [Fact]
    public void Address_at_the_top_of_the_cv_is_left_out_and_the_intro_stays_short()
    {
        const string cv = """
            Ayşe Yılmaz
            Adres
            Örnek Mah. Cumhuriyet Cad. No:12
            Kadıköy / İstanbul
            Eğitim
            Gedik Üniversitesi Bilgisayar Mühendisliği
            Beceriler: Python, SQL
            Staj: Kent kart verisi üzerinde raporlama yaptım.
            Proje: Rulman titreşim verisi analizi
            Proje: Sensör panosu tasarladım.
            """;

        var goal = StudentVoice.Intro(
            "Gedik Üniversitesi",
            "Bilgisayar Mühendisliği",
            ["Python", "SQL"],
            "Örnek Mah. Cumhuriyet Cad. No:12 adresinde oturuyorum. Python alanlarında çalışmaktayım.",
            cv);

        Assert.DoesNotContain("Örnek Mah", goal);
        Assert.DoesNotContain("Cumhuriyet", goal);
        Assert.DoesNotContain("Kadıköy", goal);
        Assert.DoesNotContain("oturuyorum", goal);
        Assert.Contains("Gedik Üniversitesi Bilgisayar Mühendisliği öğrencisiyim.", goal);
        Assert.Contains("Python ve SQL alanlarında çalışmaktayım.", goal);
        Assert.Contains("Kent kart verisi üzerinde raporlama yaptım.", goal);
        Assert.InRange(goal.Split('.', StringSplitOptions.RemoveEmptyEntries).Length, 2, 4);
    }

    [Fact]
    public void About_prose_stays_and_the_address_and_a_second_skill_list_do_not()
    {
        const string cv = """
            Ayşe Yılmaz
            Ahmet Yesevi Mah. Pendik/İstanbul
            Hakkında
            Oyun geliştirme ve üç boyutlu modelleme ile ilgileniyorum.
            Eğitim
            İstanbul Gedik Üniversitesi Bilgisayar Mühendisliği
            Beceriler: Unreal Engine, C#, Blender
            başarımı projelerle birlikte
            Proje: Bir oyun sahnesi tasarladım.
            """;

        var goal = StudentVoice.Intro(
            "İstanbul Gedik Üniversitesi",
            "Bilgisayar Mühendisliği",
            ["Unreal Engine", "C#", "Blender", "ASP.NET Core"],
            "Unreal Engine, Python, Blender ve C++ alanlarında çalışmaktayım. Ahmet Yesevi Mah. Pendik/İstanbul.",
            cv);

        var parts = goal.Split("\n\n");
        Assert.Equal(2, parts.Length);
        Assert.Equal("Oyun geliştirme ve üç boyutlu modelleme ile ilgileniyorum.", parts[0]);
        Assert.DoesNotContain("Ahmet Yesevi", goal);
        Assert.DoesNotContain("Pendik", goal);
        Assert.DoesNotContain("başarımı", goal);
        Assert.Contains("İstanbul Gedik Üniversitesi Bilgisayar Mühendisliği öğrencisiyim.", parts[1]);
        Assert.Equal(1, parts[1].Split("alanlarında çalışmaktayım").Length - 1);
        Assert.Contains("Bir oyun sahnesi tasarladım.", parts[1]);
    }

    [Fact]
    public void Profile_heading_is_copied_and_the_extra_sentences_do_not_repeat_it()
    {
        const string cv = """
            Ayşe Yılmaz
            Ahmet Yesevi Mah. Pendik/İstanbul
            Profil
            Gedik Üniversitesi Bilgisayar Mühendisliği öğrencisiyim. Python ve SQL ile ilgileniyorum.
            Bitirme projesi: Rulman titreşim verisi analizi
            Staj: Sensör verisi üzerinde raporlama yaptım.
            """;

        var goal = StudentVoice.Intro(
            "Gedik Üniversitesi",
            "Bilgisayar Mühendisliği",
            ["Python", "SQL"],
            "Gedik Üniversitesi Bilgisayar Mühendisliği öğrencisiyim. Python ve SQL alanlarında çalışmaktayım.",
            cv);

        var parts = goal.Split("\n\n");
        Assert.Equal(2, parts.Length);
        Assert.Equal("Gedik Üniversitesi Bilgisayar Mühendisliği öğrencisiyim. Python ve SQL ile ilgileniyorum.", parts[0]);
        Assert.DoesNotContain("Ahmet Yesevi", goal);
        Assert.DoesNotContain("Pendik", goal);
        Assert.DoesNotContain("öğrencisiyim", parts[1]);
        Assert.DoesNotContain("alanlarında çalışmaktayım", parts[1]);
        Assert.Contains("Rulman titreşim verisi analizi", parts[1]);
        Assert.Contains("raporlama yaptım", parts[1]);
        Assert.InRange(parts[1].Split('.', StringSplitOptions.RemoveEmptyEntries).Length, 2, 4);
    }

    [Fact]
    public void Cv_without_an_about_section_still_gets_an_intro()
    {
        var goal = StudentVoice.Intro(
            "Gedik Üniversitesi",
            "Bilgisayar Mühendisliği",
            ["Python", "SQL"],
            "",
            Cv);

        Assert.DoesNotContain("\n\n", goal);
        Assert.Contains("Gedik Üniversitesi Bilgisayar Mühendisliği öğrencisiyim.", goal);
        Assert.Contains("Python ve SQL alanlarında çalışmaktayım.", goal);
        Assert.Contains("Rulman titreşim verisi üzerinde bitirme projesi yaptım.", goal);
    }

    [Fact]
    public void Raw_pdf_without_text_keeps_a_first_person_sentence()
    {
        const string spoken = "Veri analizi alanında çalışmaktayım ve bitirme projemi sürdürüyorum.";
        var goal = StudentVoice.Intro("", "", ["Python"], spoken, cvText: null);
        Assert.Equal(spoken, goal);
    }
}
